using System.Text.Json;

namespace Microsoft.Web.WebView2.Core
{
    internal sealed class CoreWebView2Environment;
    internal enum CoreWebView2ProcessFailedKind { BrowserProcessExited }
}

namespace WPods.Ui
{
    internal class HeadlessForm : Form
    {
        protected override void SetVisibleCore(bool value) => base.SetVisibleCore(false);
    }

    internal sealed class WebPane : IDisposable
    {
        private readonly Action<WebPane, PageMessage> onMessage;
        private string channel = "main";
        private bool disposed;
        internal static WebPane? Main { get; private set; }
        internal static WebPane? Popup { get; private set; }
        public bool Ready { get; private set; }

        public WebPane(Action<WebPane, PageMessage> onMessage,
            Action<WebPane, Microsoft.Web.WebView2.Core.CoreWebView2ProcessFailedKind> onFailed) => this.onMessage = onMessage;

        public static Task<Microsoft.Web.WebView2.Core.CoreWebView2Environment> CreateEnvironmentAsync() =>
            Task.FromResult(new Microsoft.Web.WebView2.Core.CoreWebView2Environment());

        public Task InitializeAsync(Microsoft.Web.WebView2.Core.CoreWebView2Environment environment, nint parent,
            string page, Color background)
        {
            channel = page == "popup.html" ? "popup" : page == "osd.html" ? "osd" : "main";
            if (channel == "main") Main = this;
            if (channel == "popup") Popup = this;
            Ready = true;
            onMessage(this, new PageMessage { Type = "ready" });
            return Task.CompletedTask;
        }

        internal void Dispatch(PageMessage message) { if (!disposed) onMessage(this, message); }
        public void Post(string json) { if (Ready && !disposed) BridgeOutput.Write(channel, json); }
        public void SetBounds(Rectangle bounds) { }
        public void SetVisible(bool visible) { }
        public void SetBackground(Color background) { }
        public void Focus()
        {
            if (channel != "popup") return;
            if (int.TryParse(Environment.GetEnvironmentVariable("WINDOWSDOCK_PODS_PARENT"), out var parent))
                NativeUi.AllowSetForegroundWindow(parent);
            BridgeOutput.Write("host", "{\"type\":\"focusPopup\"}");
        }
        public void NotifyMoved() { }
        public Task SuspendAsync() => Task.CompletedTask;
        public void Dispose() { disposed = true; Ready = false; if (Main == this) Main = null; if (Popup == this) Popup = null; }
    }

    internal static class BridgeOutput
    {
        private static readonly Lock Gate = new();
        internal static void Write(string channel, string json)
        {
            lock (Gate)
            {
                Console.Out.WriteLine("{\"channel\":" + JsonSerializer.Serialize(channel) + ",\"message\":" + json + "}");
                Console.Out.Flush();
            }
        }
        internal static void Notify(string text) => Write("alert", JsonSerializer.Serialize(new { type = "notification", text }));
    }

    internal sealed partial class TrayApp
    {
        internal void StopFromDock() => _ui.Post(_ => Exit(), null);
    }
}
