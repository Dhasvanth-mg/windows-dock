using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace WindowsDock;

internal sealed class PodsConnection : IDisposable
{
    private readonly SemaphoreSlim writes = new(1, 1);
    private readonly SemaphoreSlim start = new(1, 1);
    private readonly CancellationTokenSource lifetime = new();
    private Process? process;
    private int generation;
    private bool disposed;
    internal event Action<string, JsonElement>? Message;
    internal event Action<string>? Failed;
    internal bool Running => process is { HasExited: false };
    internal int? ProcessId => Running ? process!.Id : null;

    internal async Task StartAsync(CancellationToken token)
    {
        await start.WaitAsync(token);
        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (Running) { await SendAsync(new { type = "ready" }, token); return; }
            var engine = DockPods.FindEngine(DockPods.Load()) ??
                throw new IOException("Install the AirPods Bluetooth bridge once, or choose its existing folder in Setup.");
            var executable = Path.Combine(AppContext.BaseDirectory, "WindowsDock.PodsHost.exe");
            if (!File.Exists(executable)) throw new IOException("This dock build has no AirPods backend. Use the complete release package.");
            var info = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = new UTF8Encoding(false),
                WorkingDirectory = Path.GetDirectoryName(executable)! };
            info.Environment["WINDOWSDOCK_PODS_PARENT"] = Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            foreach (var argument in new[] { "--engine", engine, "--data", DockData.FilePath("AirPods") }) info.ArgumentList.Add(argument);
            process?.Dispose();
            process = Process.Start(info) ?? throw new IOException("Could not start the AirPods backend.");
            var current = ++generation;
            _ = ReadAsync(process, current);
            _ = DrainErrorsAsync(process);
        }
        finally { start.Release(); }
    }

    private async Task ReadAsync(Process child, int current)
    {
        try
        {
            while (await child.StandardOutput.ReadLineAsync(lifetime.Token) is { } line)
            {
                if (line.Length > 512 * 1024) throw new IOException("AirPods backend message exceeds its limit.");
                using var document = JsonDocument.Parse(line, new JsonDocumentOptions { MaxDepth = 32 });
                var root = document.RootElement;
                if (current != generation) break;
                var channel = root.GetProperty("channel").GetString();
                if (channel is "main" or "popup" or "osd" or "host" or "alert")
                    Message?.Invoke(channel, root.GetProperty("message").Clone());
            }
            if (!disposed && current == generation) Failed?.Invoke("AirPods backend stopped. Reconnect to try again.");
        }
        catch (Exception error) when (error is IOException or JsonException or InvalidOperationException or OperationCanceledException or ObjectDisposedException)
        {
            if (!disposed && current == generation) Failed?.Invoke(error.Message);
        }
    }

    private static async Task DrainErrorsAsync(Process child)
    {
        try { while (await child.StandardError.ReadLineAsync() != null) { } }
        catch (Exception error) when (error is IOException or ObjectDisposedException or InvalidOperationException) { }
    }

    internal async Task SendAsync(object message, CancellationToken token, string channel = "main")
    {
        var text = JsonSerializer.Serialize(new { channel, message });
        if (text.Length > 32768) throw new ArgumentException("AirPods command is too large.");
        await writes.WaitAsync(token);
        try
        {
            var child = process;
            if (disposed || child is not { HasExited: false }) throw new IOException("AirPods backend is not connected.");
            await child.StandardInput.WriteLineAsync(text.AsMemory(), token);
            await child.StandardInput.FlushAsync(token);
        }
        finally { writes.Release(); }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        ++generation;
        lifetime.Cancel();
        var child = process;
        process = null;
        if (child != null)
        {
            try { child.StandardInput.Close(); } catch (Exception error) when (error is IOException or ObjectDisposedException or InvalidOperationException) { }
            _ = Task.Run(async () =>
            {
                try
                {
                    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(8));
                    await child.WaitForExitAsync(deadline.Token);
                }
                catch (OperationCanceledException) { try { if (!child.HasExited) child.Kill(entireProcessTree: false); } catch (Exception error) when (error is InvalidOperationException or Win32Exception) { } }
                finally { child.Dispose(); }
            });
        }
    }

    internal static async Task<string> DownloadSetupAsync(CancellationToken token)
    {
        var directory = DockData.FilePath("AirPodsSetup");
        Directory.CreateDirectory(directory);
        var destination = Path.Combine(directory, "WPods-0.4.4-Setup.exe");
        if (File.Exists(destination) && await VerifiedAsync(destination, token)) return destination;
        var pending = destination + ".download-" + Guid.NewGuid().ToString("N");
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            using var response = await client.GetAsync(DockPods.InstallerUrl, HttpCompletionOption.ResponseHeadersRead, token);
            response.EnsureSuccessStatusCode();
            await using (var input = await response.Content.ReadAsStreamAsync(token))
            await using (var output = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, true))
            {
                var buffer = new byte[65536];
                int count;
                long total = 0;
                while ((count = await input.ReadAsync(buffer, token)) > 0)
                {
                    total += count;
                    if (total > 140 * 1024 * 1024) throw new IOException("Bridge installer exceeds the expected download size.");
                    await output.WriteAsync(buffer.AsMemory(0, count), token);
                }
            }
            if (!await VerifiedAsync(pending, token)) throw new IOException("The bridge installer failed its SHA-256 integrity check.");
            File.Move(pending, destination, true);
            return destination;
        }
        finally { if (File.Exists(pending)) File.Delete(pending); }
    }

    private static async Task<bool> VerifiedAsync(string path, CancellationToken token)
    {
        await using var file = File.OpenRead(path);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(file, token)) == DockPods.InstallerHash;
    }
}
