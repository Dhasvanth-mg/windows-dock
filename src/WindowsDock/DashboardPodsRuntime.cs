using System.Collections.Concurrent;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace WindowsDock;

public partial class DashboardWindow
{
    private readonly PodsState podsState = new();
    private readonly HashSet<Action> podsViews = [];
    private readonly ConcurrentQueue<(PodsConnection Source, string Channel, JsonElement Message)> podsMessages = new();
    private PodsConnection? podsConnection;
    private CancellationTokenSource? podsIdle;
    private int podsDispatching;
    private int podsQueued;
    private int podsResync;
    private Window? podsNotification;
    private Window? podsWidgetWindow;
    private StackPanel? podsWidgetBody;
    private bool podsRecording;
    private string? podsOffersKey;

    private void InitializePods()
    {
        if (DockPods.Load().Monitor) _ = StartPodsAsync();
        Closed += (_, _) =>
        {
            podsIdle?.Cancel();
            podsConnection?.Dispose();
            podsConnection = null;
            podsNotification?.Close();
        };
    }

    private async Task StartPodsAsync()
    {
        if (closed) return;
        podsIdle?.Cancel();
        podsIdle?.Dispose();
        podsIdle = null;
        if (podsConnection == null)
        {
            var connection = new PodsConnection();
            podsConnection = connection;
            connection.Message += (channel, message) =>
            {
                if (closed || podsConnection != connection) return;
                if (Interlocked.Increment(ref podsQueued) > 128)
                {
                    Interlocked.Decrement(ref podsQueued);
                    Interlocked.Exchange(ref podsResync, 1);
                    return;
                }
                podsMessages.Enqueue((connection, channel, message));
                if (Interlocked.Exchange(ref podsDispatching, 1) == 0)
                    Dispatcher.InvokeAsync(FlushPods, DispatcherPriority.Background);
            };
            connection.Failed += message => Dispatcher.InvokeAsync(() =>
            {
                if (podsConnection != connection) return;
                podsState.Clear(message);
                RefreshPodsViews();
            });
        }
        try { await podsConnection.StartAsync(lifetime.Token); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception or OperationCanceledException or InvalidOperationException)
        {
            if (!closed) { podsState.Fail(error.Message); RefreshPodsViews(); }
        }
    }

    private void FlushPods()
    {
        Interlocked.Exchange(ref podsDispatching, 0);
        if (closed) return;
        while (podsMessages.TryDequeue(out var next))
        {
            Interlocked.Decrement(ref podsQueued);
            if (next.Source != podsConnection) continue;
            try
            {
                podsState.Apply(next.Channel, next.Message);
                if (next.Channel == "host" && PodsState.String(PodsState.Property(next.Message, "type")) == "show")
                {
                    if (podsWidgetBody is { IsVisible: true, IsHitTestVisible: true } && podsWidgetWindow != null) podsWidgetWindow.Close();
                    else { Activate(); ShowPodsWidget(); }
                }
                if (next.Channel == "host" && PodsState.String(PodsState.Property(next.Message, "type")) == "focusPopup")
                {
                    podsNotification?.Activate();
                    podsNotification?.MoveFocus(new System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.First));
                }
                if (next.Channel == "osd" && DockPods.Load().Alerts)
                {
                    var items = PodsState.Array(PodsState.Property(next.Message, "items"));
                    if (items.Length > 0) ShowPodsNotice("AirPods", string.Join("\n", items.Select(item =>
                        PodsState.String(PodsState.Property(item, "title")) + " · " + PodsState.String(PodsState.Property(item, "detail")))));
                }
                if (next.Channel == "alert" && DockPods.Load().Alerts) ShowPodsNotice("AirPods", podsState.Notice ?? "");
            }
            catch (JsonException) { podsState.Fail("The AirPods backend sent an unsupported state. Reconnect to refresh it."); }
        }
        ShowPodsOffers();
        RefreshPodsViews();
        if (Interlocked.Exchange(ref podsResync, 0) != 0) _ = SendPodsAsync(new { type = "ready" });
    }

    private void RefreshPodsViews() { foreach (var render in podsViews.ToArray()) render(); }

    private void SetPodsRecording(bool value)
    {
        if (podsRecording == value) return;
        podsRecording = value;
        if (value || podsConnection is { Running: true }) _ = SendPodsAsync(new { type = "recordHotkey", value });
    }

    private void ReleasePodsIfUnused()
    {
        if (closed || podsViews.Count > 0 || DockPods.Load().Monitor) return;
        podsIdle?.Cancel();
        podsIdle?.Dispose();
        var idle = podsIdle = new CancellationTokenSource();
        _ = StopAfterIdleAsync(idle.Token);
        async Task StopAfterIdleAsync(CancellationToken token)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(15), token);
                if (podsViews.Count == 0 && !DockPods.Load().Monitor)
                {
                    podsConnection?.Dispose();
                    podsConnection = null;
                    podsState.Clear();
                    podsNotification?.Close();
                }
            }
            catch (OperationCanceledException) { }
        }
    }

    private async Task SendPodsAsync(object message, string channel = "main")
    {
        try
        {
            podsState.ClearNotice();
            if (podsConnection is not { Running: true }) await StartPodsAsync();
            if (podsConnection is not { Running: true }) return;
            await podsConnection.SendAsync(message, lifetime.Token, channel);
        }
        catch (Exception error) when (error is IOException or InvalidOperationException or OperationCanceledException or ArgumentException)
        {
            if (!closed) podsState.Fail(error.Message);
        }
        if (!closed) RefreshPodsViews();
    }

    private Window NewPodsNotice(string title, StackPanel body, double height)
    {
        podsNotification?.Close();
        var window = new Window { Width = 360, Height = height, ResizeMode = ResizeMode.NoResize,
            WindowStyle = WindowStyle.None, ShowInTaskbar = false, ShowActivated = false, Topmost = true,
            Background = assistantShell, Foreground = AssistantInk, FontFamily = FontFamily, UseLayoutRounding = true };
        ApplyDashboardResources(window);
        var content = new StackPanel();
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        var dismiss = IconButton(0xE711, "Dismiss AirPods notification", () => window.Close());
        DockPanel.SetDock(dismiss, Dock.Right);
        header.Children.Add(dismiss);
        header.Children.Add(Text(title, 15, AssistantInk, true));
        content.Children.Add(header);
        content.Children.Add(body);
        window.Content = new Border { Child = content, Padding = new Thickness(16), BorderBrush = AssistantRule,
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8) };
        DockWindowFrame.Attach(window, () => false);
        var screen = TaskbarScreen();
        var dpi = VisualTreeHelper.GetDpi(this);
        window.Left = (screen.Bounds.Left + screen.Bounds.Width / 2d) / dpi.DpiScaleX - window.Width / 2;
        window.Top = Math.Max(screen.WorkingArea.Top / dpi.DpiScaleY,
            DockTaskbar.AnchorTop(screen.Bounds, dpi.DpiScaleY) / dpi.DpiScaleY - height - 10);
        podsNotification = window;
        window.Closed += (_, _) => { if (podsNotification == window) podsNotification = null; };
        window.PreviewKeyDown += (_, args) => { if (args.Key == System.Windows.Input.Key.Escape) { args.Handled = true; window.Close(); } };
        window.Show();
        return window;
    }

    private void ShowPodsNotice(string title, string detail)
    {
        var body = new StackPanel();
        body.Children.Add(Text(detail, 12, AssistantSecondary));
        var window = NewPodsNotice(title, body, 134);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        timer.Tick += (_, _) => window.Close();
        window.Closed += (_, _) => timer.Stop();
        timer.Start();
    }

    private void ShowPodsOffers()
    {
        if (!DockPods.Load().Nearby) return;
        var offers = PodsState.Array(podsState.Get("offers"));
        var key = string.Join("|", offers.Select(item => PodsState.String(PodsState.Property(item, "id")) + ":" +
            PodsState.String(PodsState.Property(item, "state"))));
        if (key == podsOffersKey) return;
        podsOffersKey = key;
        if (offers.Length == 0) return;
        var body = new StackPanel();
        foreach (var offer in offers.Take(3))
        {
            var id = PodsState.String(PodsState.Property(offer, "id"));
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            var connect = ActionButton("Connect", () => _ = SendPodsAsync(new { type = "popupConnect", id }, "popup"));
            connect.IsEnabled = PodsState.String(PodsState.Property(offer, "state")) != "connecting";
            DockPanel.SetDock(connect, Dock.Right);
            row.Children.Add(connect);
            var detail = new StackPanel();
            detail.Children.Add(Text(PodsState.String(PodsState.Property(offer, "name")) ?? "AirPods", 13, AssistantInk));
            var batteries = PodsState.Property(offer, "batteries");
            var levels = new[] { "left", "right", "case", "headphone" }.Select(part =>
            {
                var reading = PodsState.Property(batteries, part);
                var percent = PodsState.Number(PodsState.Property(reading, "pct"));
                return percent is { } charge ? part + " " + charge + "%" + (PodsState.Bool(PodsState.Property(reading, "charging")) == true ? " charging" : "") : null;
            }).Where(part => part != null);
            detail.Children.Add(Text(string.Join(" · ", levels), 11, AssistantSecondary));
            row.Children.Add(detail);
            body.Children.Add(row);
        }
        var ids = offers.Select(offer => PodsState.String(PodsState.Property(offer, "id"))).Where(id => id != null).ToArray();
        body.Children.Add(QuietButton("Not now", () => { _ = SendPodsAsync(new { type = "popupDismiss", ids }, "popup"); podsNotification?.Close(); }));
        NewPodsNotice("AirPods nearby", body, 108 + Math.Min(3, offers.Length) * 42);
    }
}
