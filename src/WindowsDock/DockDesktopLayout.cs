using System.Runtime.InteropServices;

namespace WindowsDock;

internal sealed class DockDesktopLayout : IDisposable
{
    [StructLayout(LayoutKind.Sequential)] private struct Point { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct Rectangle { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct Placement
    { public uint Length, Flags, Show; public Point Minimum, Maximum; public Rectangle Normal; }
    private readonly nint handle;
    private readonly uint process;
    private readonly Placement original;
    private readonly Rectangle placed;
    private bool disposed;
    private DockDesktopLayout(nint handle, uint process, Placement original, Rectangle placed)
    { this.handle = handle; this.process = process; this.original = original; this.placed = placed; }

    internal static DockDesktopLayout? Beside(DesktopTarget target, nint chat)
    {
        var screen = System.Windows.Forms.Screen.FromHandle((nint)target.Handle);
        var work = screen.WorkingArea;
        var dpi = Math.Max(96, GetDpiForWindow((nint)target.Handle));
        var width = Math.Min((int)(480 * dpi / 96), (int)(work.Width * .42));
        var gap = (int)(8 * dpi / 96);
        var height = Math.Min(work.Height, (int)(700 * dpi / 96));
        SetWindowPos(chat, 0, work.Right - width, work.Top + (work.Height - height) / 2, width, height, 0x14);
        var placement = new Placement { Length = (uint)Marshal.SizeOf<Placement>() };
        if (!GetWindowPlacement((nint)target.Handle, ref placement) || work.Width - width - gap < 420 * dpi / 96) return null;
        if (placement.Show == 0) placement.Show = 1;
        var handle = (nint)target.Handle;
        GetWindowThreadProcessId(handle, out var process);
        if (process != target.ProcessId) return null;
        if (placement.Show == 3) ShowWindow(handle, 9);
        if (!SetWindowPos(handle, 0, work.Left, work.Top, work.Width - width - gap, work.Height, 0x14))
        { SetWindowPlacement(handle, ref placement); return null; }
        if (!GetWindowRect(handle, out var placed)) { SetWindowPlacement(handle, ref placement); return null; }
        return new(handle, process, placement, placed);
    }
    public void Dispose()
    {
        if (disposed) return; disposed = true;
        GetWindowThreadProcessId(handle, out var currentProcess);
        if (currentProcess != process || !GetWindowRect(handle, out var current) ||
            current.Left != placed.Left || current.Top != placed.Top || current.Right != placed.Right || current.Bottom != placed.Bottom) return;
        var saved = original; SetWindowPlacement(handle, ref saved);
        if (!IsWindowVisible(handle)) SetWindowPos(handle, 0, 0, 0, 0, 0, 0x57);
    }
    [DllImport("user32")] private static extern uint GetDpiForWindow(nint window);
    [DllImport("user32")] private static extern bool GetWindowRect(nint window, out Rectangle bounds);
    [DllImport("user32")] private static extern bool GetWindowPlacement(nint window, ref Placement placement);
    [DllImport("user32")] private static extern bool SetWindowPlacement(nint window, ref Placement placement);
    [DllImport("user32")] private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32")] private static extern bool ShowWindow(nint window, int command);
    [DllImport("user32")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(nint window, out uint process);
}
