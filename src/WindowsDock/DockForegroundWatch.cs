using System.Runtime.InteropServices;
using System.Text;

namespace WindowsDock;

// Observe activation and, only while a panel is visible, outside button presses. Input is never consumed.
internal sealed class DockForegroundWatch : IDisposable
{
    private readonly WinEvent callback;
    private readonly MouseEvent mouseCallback;
    private GCHandle root;
    private GCHandle mouseRoot;
    private nint hook;
    private nint mouseHook;
    private bool disposed;
    internal bool IsListening => hook != 0;
    internal bool WatchingClicks => mouseHook != 0;
    internal DockForegroundWatch(Action changed, Action<nint, bool> clicked)
    {
        callback = (_, _, window, _, _, _, _) => { if (window != 0) changed(); };
        mouseCallback = (code, message, data) =>
        {
            var value = message.ToInt64();
            if (code >= 0 && value is 0x0201 or 0x0204 or 0x0207 or 0x020B or 0x0202 or 0x0205 or 0x0208 or 0x020C)
            {
                var window = WindowFromPoint(new NativePoint { X = Marshal.ReadInt32(data), Y = Marshal.ReadInt32(data, 4) });
                if (window != 0 && !BelongsToDock(window))
                {
                    var taskbar = IsTaskbar(window); var down = value is 0x0201 or 0x0204 or 0x0207 or 0x020B;
                    if (taskbar ? !down : down) clicked(window, taskbar);
                }
            }
            return CallNextHookEx(0, code, message, data);
        };
        root = GCHandle.Alloc(callback);
        mouseRoot = GCHandle.Alloc(mouseCallback);
        hook = SetWinEventHook(3, 3, 0, callback, 0, 0, 0);
    }
    internal void WatchClicks(bool visible)
    {
        if (disposed && visible) return;
        if (visible && mouseHook == 0) mouseHook = SetWindowsHookExW(14, mouseCallback, GetModuleHandleW(null), 0);
        else if (!visible && mouseHook != 0) { UnhookWindowsHookEx(mouseHook); mouseHook = 0; }
    }
    private static bool IsTaskbar(nint window)
    {
        var name = new StringBuilder(80); GetClassNameW(GetAncestor(window, 2), name, name.Capacity);
        return name.ToString() is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd";
    }
    internal static nint Foreground => GetForegroundWindow();
    internal static bool BelongsToDock(nint window)
    {
        for (var depth = 0; window != 0 && depth < 16; depth++, window = GetWindow(window, 4))
            if (GetWindowThreadProcessId(window, out var process) != 0 && process == Environment.ProcessId) return true;
        return false;
    }
    internal static bool Enabled(nint window) => window == 0 || IsWindowEnabled(window);
    public void Dispose()
    {
        disposed = true;
        WatchClicks(false);
        if (hook != 0) { UnhookWinEvent(hook); hook = 0; }
        if (root.IsAllocated) root.Free();
        if (mouseRoot.IsAllocated) mouseRoot.Free();
        GC.KeepAlive(callback);
        GC.KeepAlive(mouseCallback);
    }
    [StructLayout(LayoutKind.Sequential)] private struct NativePoint { internal int X, Y; }
    private delegate nint MouseEvent(int code, nint message, nint data);
    private delegate void WinEvent(nint hook, uint eventType, nint window, int objectId, int childId, uint thread, uint time);
    [DllImport("user32")] private static extern nint SetWinEventHook(uint first, uint last, nint module, WinEvent callback, uint process, uint thread, uint flags);
    [DllImport("user32")] private static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32")] private static extern nint GetForegroundWindow();
    [DllImport("user32")] private static extern nint GetWindow(nint window, uint relation);
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("user32")] private static extern bool IsWindowEnabled(nint window);
    [DllImport("user32", ExactSpelling = true)] private static extern nint SetWindowsHookExW(int id, MouseEvent callback, nint module, uint thread);
    [DllImport("user32")] private static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32")] private static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);
    [DllImport("user32")] private static extern nint WindowFromPoint(NativePoint point);
    [DllImport("user32")] private static extern nint GetAncestor(nint window, uint flags);
    [DllImport("user32", ExactSpelling = true, CharSet = CharSet.Unicode)] private static extern int GetClassNameW(nint window, StringBuilder name, int capacity);
    [DllImport("kernel32", ExactSpelling = true, CharSet = CharSet.Unicode)] private static extern nint GetModuleHandleW(string? name);
}
