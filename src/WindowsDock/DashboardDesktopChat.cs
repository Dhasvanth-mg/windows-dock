using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;

namespace WindowsDock;

public partial class DashboardWindow
{
    private sealed record DesktopChatBinding(AssistantPersona Persona, Window OriginalOwner, ContentControl Host, FrameworkElement Content,
        Action Prepare, Action<Window> OwnerChanged, Func<bool> Busy, Action Pause, Func<Task> Continue, Func<bool> PendingScreenTask, CancellationToken Lifetime)
    { internal Window ReturnOwner { get; set; } = OriginalOwner; }
    private sealed record DesktopChat(Window Window, DesktopChatBinding Binding, Guid Grant, Action Refresh);
    private DesktopChat? desktopChat;
    private bool DesktopChatVisible => desktopChat?.Window.IsVisible == true;

    private void OpenDesktopChat(DesktopChatBinding binding)
    {
        var grant = desktopAccess.AuthorityId;
        if (desktopChat is { } existing && existing.Binding == binding && existing.Grant == grant) { existing.Window.Show(); existing.Window.Activate(); return; }
        desktopChat?.Window.Close();
        binding.Prepare();
        var window = new Window { Title = "AI mode · " + binding.Persona.Name, Width = 480, Height = 700,
            MinWidth = 340, MinHeight = 440, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.CanResizeWithGrip,
            ShowInTaskbar = false, Topmost = true, Background = assistantShell, Foreground = AssistantInk, FontFamily = FontFamily, FontSize = FontSize };
        window.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/WindowsDock;component/DashboardControls.xaml", UriKind.Relative) });
        ApplyDashboardResources(window); DockWindowFrame.Attach(window, () => false);
        var root = new DockPanel { Margin = new Thickness(14) };
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var close = IconButton(0xE711, "Close AI chat and stop access", window.Close); DockPanel.SetDock(close, Dock.Right); header.Children.Add(close);
        var stop = QuietButton("Stop access", desktopAccess.Stop); AutomationProperties.SetName(stop, "Stop AI screen access");
        DockPanel.SetDock(stop, Dock.Right); header.Children.Add(stop);
        var pause = QuietButton("Pause"); AutomationProperties.SetName(pause, "Pause or continue AI task");
        pause.Margin = new Thickness(0, 0, 10, 0); DockPanel.SetDock(pause, Dock.Right); header.Children.Add(pause);
        var heading = Text("AI mode", 15, AssistantInk, true); heading.VerticalAlignment = VerticalAlignment.Center;
        heading.MouseLeftButtonDown += (_, args) => { if (args.LeftButton == MouseButtonState.Pressed) window.DragMove(); };
        header.Children.Add(heading); DockPanel.SetDock(header, Dock.Top); root.Children.Add(header);
        var host = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        root.Children.Add(host); window.Content = root;
        var placeholder = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        placeholder.Children.Add(Text("Chat is open beside the app", 14, AssistantSecondary));
        placeholder.Children.Add(ActionButton("Show AI chat", () => { window.Show(); window.Activate(); }));
        binding.Host.Content = placeholder;
        host.Content = binding.Content;
        binding.OwnerChanged(window);
        DockDesktopLayout? layout = null;
        void Refresh()
        {
            stop.IsEnabled = desktopAccess.Allows(binding.Persona.Id);
            pause.Content = binding.Busy() ? "Pause" : "Continue task";
            heading.Text = stop.IsEnabled ? "AI mode" : "Screen access off";
        }
        desktopChat = new(window, binding, grant, Refresh);
        pause.Click += async (_, _) => { if (binding.Busy()) binding.Pause(); else await binding.Continue(); Refresh(); };
        void AccessChanged()
        {
            if (!Dispatcher.HasShutdownStarted) Dispatcher.BeginInvoke(() =>
            {
                if (!desktopAccess.Allows(binding.Persona.Id)) { layout?.Dispose(); layout = null; }
                Refresh();
            });
        }
        desktopAccess.Changed += AccessChanged;
        var registration = binding.Lifetime.Register(() => Dispatcher.BeginInvoke(window.Close));
        window.Closed += (_, _) =>
        {
            registration.Dispose(); desktopAccess.Changed -= AccessChanged;
            if (desktopChat?.Window == window) desktopChat = null;
            if (desktopAccess.AuthorityId == grant && desktopAccess.Allows(binding.Persona.Id)) desktopAccess.Stop();
            layout?.Dispose(); host.Content = null;
            binding.Host.Content = binding.Content;
            binding.OwnerChanged(binding.ReturnOwner);
            ReportDockVisibility(HasVisibleDockSurface);
            if (releaseWhenIdle && !IsVisible && !HasActiveWork) idleExit.Start();
        };
        window.Show();
        if (desktopAccess.Target is { } target) layout = DockDesktopLayout.Beside(target, new WindowInteropHelper(window).Handle);
        Refresh(); ReportDockVisibility(true);
    }
}
