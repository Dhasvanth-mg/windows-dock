using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace WindowsDock;

internal sealed class DockClipboardMonitor : IDisposable
{
    private readonly Thread thread;
    private readonly Func<ClipboardCapture?> read;
    private nint window;
    private int disposed, listening;
    private readonly SubclassProc callback;
    private uint previousSequence = uint.MaxValue;
    private int retries;

    private DockClipboardMonitor(Func<ClipboardCapture?>? source)
    {
        read = source ?? DockClipboardCapture.ReadCurrent;
        callback = Handle;
        thread = new Thread(Run) { IsBackground = true, Name = "Clipboard listener" };
        thread.SetApartmentState(ApartmentState.STA); thread.Start();
    }
    internal static DockClipboardMonitor Start(Func<ClipboardCapture?>? source = null) => new(source);
    internal bool IsListening => Volatile.Read(ref listening) != 0;
    private void Run()
    {
        var isolation = DockData.RootOverride == null ? "" : "." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(DockData.Root)))[..16];
        using var gate = new Mutex(false, @"Local\WindowsDock.ClipboardHistory.Monitor" + isolation);
        bool owns;
        try { owns = gate.WaitOne(TimeSpan.FromSeconds(3)); }
        catch (AbandonedMutexException) { owns = true; }
        if (!owns) return;
        try
        {
            if (Volatile.Read(ref disposed) != 0) return;
            try { DockClipboardStore.MigratePins(); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or Microsoft.Data.Sqlite.SqliteException or CryptographicException)
            { DockLog.Write("clipboard", "Existing pins could not be migrated yet.", error); }
            var target = CreateWindowExW(0, "STATIC", "Windows Dock clipboard listener", 0, 0, 0, 0, 0, new nint(-3), 0, 0, 0);
            if (target == 0) return;
            Interlocked.Exchange(ref window, target);
            try
            {
                if (Volatile.Read(ref disposed) != 0 || !SetWindowSubclass(target, callback, 1, 0) || !AddClipboardFormatListener(target)) return;
                Volatile.Write(ref listening, 1); SetTimer(target, 1, 140, 0);
                while (GetMessageW(out var message, 0, 0, 0) > 0) { TranslateMessage(ref message); DispatchMessageW(ref message); }
            }
            finally { Volatile.Write(ref listening, 0); RemoveClipboardFormatListener(target); RemoveWindowSubclass(target, callback, 1); KillTimer(target, 1); DestroyWindow(target); Interlocked.Exchange(ref window, 0); }
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        { DockLog.Write("clipboard", "Clipboard listener could not continue.", error); }
        finally { gate.ReleaseMutex(); }
    }
    private nint Handle(nint target, uint message, nint wParam, nint lParam, nuint id, nuint data)
    {
        try
        {
            if (message == 0x031D) { retries = 0; KillTimer(target, 1); SetTimer(target, 1, 140, 0); return 0; }
            if (message == 0x0010) { DestroyWindow(target); return 0; }
            if (message == 0x0002) { PostQuitMessage(0); return 0; }
            if (message == 0x0113 && wParam == 1)
            {
                KillTimer(target, 1);
                if (Volatile.Read(ref disposed) != 0 || !DockClipboardStore.Preferences.Recording) return 0;
                var sequence = GetClipboardSequenceNumber();
                if (sequence == previousSequence) return 0;
                try
                {
                    if (read() is { } capture) DockClipboardStore.Save(capture);
                    previousSequence = sequence; retries = 0;
                }
                catch (ExternalException) { if (++retries <= 4) SetTimer(target, 1, 140, 0); }
                return 0;
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        { DockLog.Write("clipboard", "Clipboard content could not be retained.", error); }
        return DefSubclassProc(target, message, wParam, lParam);
    }
    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0) return;
        var target = Interlocked.CompareExchange(ref window, 0, 0);
        if (target != 0) PostMessageW(target, 0x0010, 0, 0);
        if (Thread.CurrentThread != thread) thread.Join(2000);
        GC.KeepAlive(callback);
    }
    [StructLayout(LayoutKind.Sequential)] private struct Message { internal nint Window; internal uint Id; internal nint WParam, LParam; internal uint Time; internal int X, Y; internal uint Private; }
    private delegate nint SubclassProc(nint window, uint message, nint wParam, nint lParam, nuint id, nuint data);
    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)] private static extern nint CreateWindowExW(uint exStyle, string className, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint module, nint parameter);
    [DllImport("user32")] private static extern bool DestroyWindow(nint window);
    [DllImport("user32")] private static extern bool AddClipboardFormatListener(nint window);
    [DllImport("user32")] private static extern bool RemoveClipboardFormatListener(nint window);
    [DllImport("user32")] private static extern uint GetClipboardSequenceNumber();
    [DllImport("user32")] private static extern nuint SetTimer(nint window, nuint id, uint milliseconds, nint callback);
    [DllImport("user32")] private static extern bool KillTimer(nint window, nuint id);
    [DllImport("user32", ExactSpelling = true)] private static extern int GetMessageW(out Message message, nint window, uint first, uint last);
    [DllImport("user32")] private static extern bool TranslateMessage(ref Message message);
    [DllImport("user32", ExactSpelling = true)] private static extern nint DispatchMessageW(ref Message message);
    [DllImport("user32", ExactSpelling = true)] private static extern bool PostMessageW(nint window, uint message, nint wParam, nint lParam);
    [DllImport("user32")] private static extern void PostQuitMessage(int code);
    [DllImport("comctl32")] private static extern bool SetWindowSubclass(nint window, SubclassProc callback, nuint id, nuint data);
    [DllImport("comctl32")] private static extern bool RemoveWindowSubclass(nint window, SubclassProc callback, nuint id);
    [DllImport("comctl32")] private static extern nint DefSubclassProc(nint window, uint message, nint wParam, nint lParam);
}
