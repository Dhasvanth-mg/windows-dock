using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace WindowsDock;

public partial class DashboardWindow
{
    private readonly DockReturnWindow dockReturn = new();
    private DockForegroundWatch? foregroundWatch;
    private Window? returnPanel;
    private bool hidingForReturn;
    private bool outsideCheckQueued;
    private DispatcherTimer? taskbarOutsideCheck;
    internal Func<long> ReturnClock { get; set; } = static () => Environment.TickCount64;

    private bool HasVisibleDockSurface => IsVisible && !surfaceHidden || openPanels.Any(panel => panel.Window.IsVisible && !IsHosted(panel.Window));
    private void RefreshOutsideClicks() => foregroundWatch?.WatchClicks(!closed && !preparing && HasVisibleDockSurface);
    private void QueueOutsideClick(nint window, bool taskbar)
    {
        if (closed || preparing || foregroundWatch == null || Dispatcher.HasShutdownStarted || !HasVisibleDockSurface) return;
        Dispatcher.BeginInvoke(() =>
        {
            if (closed || preparing || foregroundWatch == null || !HasVisibleDockSurface) return;
            if (taskbar)
            {
                taskbarOutsideCheck ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
                taskbarOutsideCheck.Stop(); taskbarOutsideCheck.Tick -= TaskbarOutsideTick; taskbarOutsideCheck.Tick += TaskbarOutsideTick; taskbarOutsideCheck.Start();
            }
            else if (!DockForegroundWatch.BelongsToDock(window) && Mouse.Captured == null && OutsideInteractionAllowed()) HideForReturn();
        }, DispatcherPriority.Background);
    }
    private void TaskbarOutsideTick(object? sender, EventArgs args) { taskbarOutsideCheck?.Stop(); CheckOutsideDock(); }
    private bool OutsideInteractionAllowed() => DockForegroundWatch.Enabled(new WindowInteropHelper(this).Handle) &&
        (agentPanel == null || DockForegroundWatch.Enabled(new WindowInteropHelper(agentPanel).Handle));
    private void QueueOutsideCheck()
    {
        if (closed || preparing || foregroundWatch == null || Dispatcher.HasShutdownStarted || outsideCheckQueued || !HasVisibleDockSurface) return;
        outsideCheckQueued = true;
        Dispatcher.BeginInvoke(() =>
        {
            outsideCheckQueued = false;
            CheckOutsideDock();
        }, DispatcherPriority.Background);
    }
    private void CheckOutsideDock()
    {
        if (closed || preparing || hidingForReturn || !HasVisibleDockSurface || Mouse.Captured != null) return;
        var foreground = DockForegroundWatch.Foreground;
        if (foreground == 0 || DockForegroundWatch.BelongsToDock(foreground)) return;
        // A native modal file/message dialog owns the disabled window until its interaction finishes.
        if (!OutsideInteractionAllowed()) return;
        HideForReturn();
    }
    internal void HideForReturn()
    {
        if (closed || preparing || hidingForReturn || !HasVisibleDockSurface) return;
        hidingForReturn = true;
        try
        {
            dockReturn.Hide(ReturnClock());
            returnPanel = agentPanel;
            // Keep the window objects, controls, drafts and lock state. Hiding still pauses game work.
            SetDashboardSurface(false);
            Hide();
            foreach (var panel in openPanels.ToArray()) if (panel.Window.IsVisible) panel.Window.Hide();
            ReportDockVisibility(false);
        }
        finally { hidingForReturn = false; }
    }
    private void ForgetDockReturn() { dockReturn.Clear(); returnPanel = null; }

    private bool TryResumeDockSurface()
    {
        if (!dockReturn.Pending) return false;
        if (HasVisibleDockSurface) { ForgetDockReturn(); return false; }
        var recent = dockReturn.IsRecent(ReturnClock()); var panel = returnPanel;
        ForgetDockReturn();
        if (recent)
        {
            if (panel != null && openPanels.Any(item => item.Window == panel))
            {
                ShowDockPanelHost();
                agentPanel = panel; modalOpen = true;
                panel.Show();
                ActivatePanel(panel);
            }
            else
            {
                SetDashboardSurface(true);
                if (!IsVisible) Show();
                Activate();
            }
            UpdatePanelSwitchers();
            return true;
        }
        // An expired quick return starts on Today. Durable games/chats and locked panels stay saved.
        ParkToolPanel();
        codingWorkspace?.Suspend();
        compactAgents = false; dashboardOpen = true; lastDashboardPage = DashboardPage.Home;
        ConfigureWidth(); ShowPage(DashboardPage.Home); SetDashboardSurface(true);
        if (!IsVisible) Show();
        Activate();
        return true;
    }
}
