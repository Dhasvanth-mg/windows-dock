using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WindowsDock;

public partial class DashboardWindow
{
    private readonly DockDesktopSession desktopAccess = new();
    private sealed record ScreenControlSettings(bool Automatic = true, bool UntilStopped = true, bool KeepChat = true);
    private bool desktopHooks;
    private bool desktopHotkey;
    private const int DesktopStopKey = 0x5343;
    private HwndSource? desktopSource;
    private HwndSourceHook? desktopHook;

    private Button ScreenAccessButton(AssistantPersona persona, Window host, CancellationToken cancellation, Func<DesktopChatBinding?> chat)
    {
        var button = QuietButton("Screen access", () => ShowScreenAccess(persona, desktopChat is { } floating && floating.Binding == chat() ? floating.Window : host, chat()));
        AutomationProperties.SetName(button, "Agent screen access");
        void Refresh()
        {
            if (Dispatcher.HasShutdownStarted) return;
            Dispatcher.BeginInvoke(() =>
            {
                var enabled = desktopAccess.Allows(persona.Id);
                button.Content = enabled ? (desktopAccess.AutomaticFor(persona.Id) ? "AI: " : "Screen: ") + desktopAccess.Target?.App : "Screen access";
                button.Foreground = enabled ? good : AssistantSecondary;
                button.ToolTip = enabled ? "Sharing one app window. Ctrl+Alt+Pause stops access." : "Choose a window this agent can read and control";
            });
        }
        desktopAccess.Changed += Refresh;
        cancellation.Register(() =>
        {
            desktopAccess.Changed -= Refresh;
        });
        Refresh();
        return button;
    }

    private void EnsureDesktopHooks()
    {
        if (desktopHooks) return;
        desktopHooks = true;
        desktopAccess.Changed += () =>
        {
            if (!Dispatcher.HasShutdownStarted) Dispatcher.BeginInvoke(() =>
            {
                if (desktopAccess.Target == null && desktopHotkey)
                { UnregisterDesktopHotKey(new WindowInteropHelper(this).Handle, DesktopStopKey); desktopHotkey = false; }
                if (releaseWhenIdle && !IsVisible && !HasActiveWork) idleExit.Start(); else idleExit.Stop();
            });
        };
        desktopSource = HwndSource.FromHwnd(new WindowInteropHelper(this).EnsureHandle());
        desktopHook = (nint _, int message, nint key, nint _, ref bool handled) =>
        {
            if (message == 0x312 && key == DesktopStopKey) { desktopAccess.Stop(); handled = true; }
            return 0;
        };
        desktopSource?.AddHook(desktopHook);
        Closed += (_, _) =>
        {
            desktopChat?.Window.Close();
            desktopAccess.Dispose();
            if (desktopHotkey) UnregisterDesktopHotKey(new WindowInteropHelper(this).Handle, DesktopStopKey);
            if (desktopSource is { IsDisposed: false }) desktopSource.RemoveHook(desktopHook);
        };
    }

    private void ShowScreenAccess(AssistantPersona persona, Window owner, DesktopChatBinding? chat)
    {
        EnsureDesktopHooks();
        var window = new Window { Owner = owner, Title = "Screen access", Width = 540, Height = 690,
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,
            Topmost = true, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = assistantShell,
            Foreground = AssistantInk, FontFamily = FontFamily, FontSize = FontSize };
        window.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/WindowsDock;component/DashboardControls.xaml", UriKind.Relative) });
        ApplyDashboardResources(window); DockWindowFrame.Attach(window, () => false);
        var body = new DockPanel { Margin = new Thickness(18) };
        var top = new StackPanel(); DockPanel.SetDock(top, Dock.Top); body.Children.Add(top);
        var heading = new DockPanel();
        var close = IconButton(0xE711, "Close screen access", window.Close); DockPanel.SetDock(close, Dock.Right); heading.Children.Add(close);
        heading.Children.Add(Text("Screen access · " + persona.Name, 17, AssistantInk, true)); top.Children.Add(heading);
        var note = Text("Choose an app for this agent to work in.", 12, AssistantSecondary);
        note.TextWrapping = TextWrapping.Wrap; note.Margin = new Thickness(0, 12, 0, 12); top.Children.Add(note);
        var targets = new ComboBox { DisplayMemberPath = nameof(DesktopTarget.Label) };
        AutomationProperties.SetName(targets, "Shared app window"); top.Children.Add(Labeled("App window", targets));
        var saved = DockData.Read<ScreenControlSettings>("screen-control-settings.json") ?? new();
        var automatic = new CheckBox { Content = "AI mode · run the task without step approvals", IsChecked = saved.Automatic, Margin = new Thickness(0, 10, 0, 6) };
        var untilStopped = new CheckBox { Content = "Keep access until I stop it", IsChecked = saved.UntilStopped, Margin = new Thickness(0, 0, 0, 6) };
        var keepChat = new CheckBox { Content = "Keep chat visible beside the app", IsChecked = saved.KeepChat, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(automatic, "AI mode automatic screen control");
        AutomationProperties.SetName(untilStopped, "Keep screen access until stopped");
        AutomationProperties.SetName(keepChat, "Keep AI chat visible");
        top.Children.Add(automatic); top.Children.Add(untilStopped); top.Children.Add(keepChat);
        var feedback = Text("", 12, AssistantSecondary); feedback.TextWrapping = TextWrapping.Wrap;
        feedback.Margin = new Thickness(0, 8, 0, 8);
        var actions = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        var enable = ActionButton("Enable for " + persona.Name);
        var stop = ActionButton("Stop access", () => { desktopAccess.Stop(); feedback.Text = "Screen access is off. Pending screen actions are revoked."; });
        var refresh = QuietButton("Refresh windows");
        actions.Children.Add(enable); actions.Children.Add(stop); actions.Children.Add(refresh);
        foreach (FrameworkElement action in actions.Children) action.Margin = new Thickness(0, 0, 10, 6);
        top.Children.Add(actions); top.Children.Add(feedback);
        var preview = new Image { Stretch = Stretch.Uniform, MaxHeight = 280 };
        body.Children.Add(new Border { Background = assistantInset, BorderBrush = AssistantRule, BorderThickness = new Thickness(1), Padding = new Thickness(8), Child = preview });
        var previewButton = QuietButton("Preview shared window"); top.Children.Add(previewButton);
        top.Children.Add(Text("Ctrl+Alt+Pause stops further screen actions.", 11, AssistantSecondary));
        window.Content = body;
        refresh.Click += (_, _) => LoadTargets();
        enable.Click += async (_, _) =>
        {
            try
            {
                if (targets.SelectedItem is not DesktopTarget target) throw new ArgumentException("Select an app window first.");
                if (!desktopHotkey)
                {
                    desktopHotkey = RegisterDesktopHotKey(new WindowInteropHelper(this).Handle, DesktopStopKey, 0x4003, 0x13);
                    if (!desktopHotkey) throw new InvalidOperationException("The stop shortcut is already in use. Free Ctrl+Alt+Pause and try again.");
                }
                var settings = new ScreenControlSettings(automatic.IsChecked == true, untilStopped.IsChecked == true, keepChat.IsChecked == true);
                DockData.Save("screen-control-settings.json", settings);
                desktopAccess.Allow(persona.Id, target, settings.Automatic, settings.UntilStopped);
                feedback.Text = "Sharing “" + target.Title + "”. " + (settings.Automatic ? "The agent can continue the task automatically." : "Actions appear for review.") +
                    (settings.UntilStopped ? " Access stays on until stopped." : " Access expires in 15 minutes.");
                if (settings.Automatic && settings.KeepChat && chat != null)
                { window.Close(); OpenDesktopChat(chat); HideForReturn(); }
                if (settings.Automatic && chat?.PendingScreenTask() == true && !chat.Busy()) await chat.Continue();
            }
            catch (Exception error) when (DockActions.IsActionError(error))
            {
                if (desktopAccess.Target == null && desktopHotkey)
                { UnregisterDesktopHotKey(new WindowInteropHelper(this).Handle, DesktopStopKey); desktopHotkey = false; }
                feedback.Text = error.Message;
            }
        };
        previewButton.Click += async (_, _) =>
        {
            previewButton.IsEnabled = false;
            try
            {
                var observation = await desktopAccess.ReadAsync(persona.Id, true, lifetime.Token);
                if (observation.Image is { } media)
                {
                    using var stream = new MemoryStream(media.Bytes);
                    var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = stream; bitmap.EndInit(); bitmap.Freeze(); preview.Source = bitmap;
                }
                feedback.Text = observation.Image == null ? "This app did not provide an image. Its readable controls are still available." :
                    $"Preview ready · {observation.Controls.Length} readable controls";
            }
            catch (Exception error) when (DockActions.IsActionError(error) || error is TimeoutException or OperationCanceledException)
            { feedback.Text = error is TimeoutException ? "The app did not respond in time." : error.Message; }
            finally { previewButton.IsEnabled = true; }
        };
        window.PreviewKeyDown += (_, args) => { if (args.Key == System.Windows.Input.Key.Escape) { window.Close(); args.Handled = true; } };
        LoadTargets(); window.Show();

        void LoadTargets()
        {
            var windows = DockDesktopNative.Windows(); targets.ItemsSource = windows;
            targets.SelectedItem = windows.FirstOrDefault(item => item.Handle == desktopAccess.Root?.Handle);
            if (targets.SelectedIndex < 0 && windows.Length > 0) targets.SelectedIndex = 0;
            feedback.Text = desktopAccess.Allows(persona.Id) ? "Access is enabled for this agent." : "Access is off.";
        }
    }

    [DllImport("user32", EntryPoint = "RegisterHotKey")] private static extern bool RegisterDesktopHotKey(nint window, int id, uint modifiers, uint key);
    [DllImport("user32", EntryPoint = "UnregisterHotKey")] private static extern bool UnregisterDesktopHotKey(nint window, int id);
}
