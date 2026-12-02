using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Xunit;

namespace WindowsDock.Tests;

public sealed class DockWindowFrameTests
{
    [Fact]
    public void ShowingAWindowClearsClickThroughEvenAfterItsLayeredBitWasRemoved()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var window = new Window { Width = 200, Height = 100, WindowStyle = WindowStyle.None, ShowInTaskbar = false };
                var handle = new WindowInteropHelper(window).EnsureHandle();
                try
                {
                    DockWindowFrame.SetHidden(window, true);
                    var hidden = GetWindowLongPtrW(handle, -20).ToInt64(); Assert.NotEqual(0, hidden & 0x20);
                    // WPF can remove WS_EX_LAYERED during its normal HWND style update.
                    SetWindowLongPtrW(handle, -20, new nint(hidden & ~0x80000));
                    Assert.NotEqual(0, GetWindowLongPtrW(handle, -20).ToInt64() & 0x20);
                    DockWindowFrame.SetHidden(window, false);
                    Assert.Equal(0, GetWindowLongPtrW(handle, -20).ToInt64() & (0x80000 | 0x20));
                }
                finally { window.Close(); }
            }
            catch (Exception error) { failure = error; }
        });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); Assert.True(thread.Join(10000));
        if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }
    [DllImport("user32")] private static extern nint GetWindowLongPtrW(nint window, int index);
    [DllImport("user32")] private static extern nint SetWindowLongPtrW(nint window, int index, nint value);
}
