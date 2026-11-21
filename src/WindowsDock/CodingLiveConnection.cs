using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using static WindowsDock.AgentSessions;

namespace WindowsDock;

internal sealed record CodingLiveView(bool Connected, CodingLiveState? State, CodingModel[] Models, string Reply, string Progress);

internal static class CodingLiveConnection
{
    internal static async Task WatchAsync(CodingConnection connection, string threadId, Action<CodingLiveView> changed, CancellationToken token)
    {
        var retry = 1;
        var text = "";
        string? itemId = null;
        CodingModel[] models = [];
        while (!token.IsCancellationRequested)
        {
            var failure = "Connection lost. Reconnecting…";
            try
            {
                using var connect = CancellationTokenSource.CreateLinkedTokenSource(token);
                connect.CancelAfter(TimeSpan.FromSeconds(10));
                using var server = await CodingControlServer.ConnectAsync(connection, connect.Token).ConfigureAwait(false);
                var disconnected = false;
                var state = await CodingSessionControls.InspectAsync(server, threadId, connect.Token).ConfigureAwait(false);
                models = await CodingSessionControls.ReadModelsAsync(server, connect.Token).ConfigureAwait(false);
                var progress = state.ActiveTurn == null ? "Ready" : "Working";
                server.Disconnected += () => disconnected = true;
                server.Notification += value =>
                {
                    var parameters = Property(value, "params");
                    if (String(parameters, "threadId") != threadId)
                        return;
                    var method = String(value, "method");
                    switch (method)
                    {
                        case "item/agentMessage/delta":
                            var id = String(parameters, "itemId");
                            if (itemId != id) { text = ""; itemId = id; }
                            text = DockDeskspaces.Clip(text + String(parameters, "delta"), 48000);
                            progress = "Replying";
                            break;
                        case "item/completed":
                            var item = Property(parameters, "item");
                            if (String(item, "type") == "agentMessage" && String(item, "phase") != "commentary")
                                text = DockDeskspaces.Clip(String(item, "text") ?? text, 48000);
                            progress = String(item, "type") ?? "Working";
                            break;
                        case "turn/started":
                            state = new("active", String(Property(parameters, "turn"), "id"));
                            progress = "Working";
                            break;
                        case "turn/completed":
                            state = new("idle");
                            progress = String(Property(parameters, "turn"), "status") ?? "Finished";
                            break;
                        default:
                            return;
                    }
                    changed(new(true, state, models, text, progress));
                };
                if (state.Status is "idle" or "active")
                    await server.CallAsync("thread/resume", new { threadId, excludeTurns = true }, connect.Token).ConfigureAwait(false);
                changed(new(true, state, models, text, progress));
                retry = 1;
                using var poll = new PeriodicTimer(TimeSpan.FromSeconds(3));
                while (!disconnected && await poll.WaitForNextTickAsync(token).ConfigureAwait(false))
                {
                    using var check = CancellationTokenSource.CreateLinkedTokenSource(token);
                    check.CancelAfter(TimeSpan.FromSeconds(8));
                    state = await CodingSessionControls.InspectAsync(server, threadId, check.Token).ConfigureAwait(false);
                    changed(new(true, state, models, text, state.NeedsApproval ? "Waiting for approval" : state.ActiveTurn == null ? "Ready" : progress));
                }
            }
            catch (Exception error) when (error is CodingControlException or OperationCanceledException)
            {
                if (token.IsCancellationRequested)
                    break;
                if (error is CodingControlException protocol)
                {
                    failure = protocol.Message;
                    if (protocol.Code is -32600 or -32601)
                    {
                        changed(new(false, null, models, text, failure));
                        return;
                    }
                }
            }
            if (token.IsCancellationRequested)
                break;
            changed(new(false, null, models, text, failure));
            try { await Task.Delay(TimeSpan.FromSeconds(retry), token).ConfigureAwait(false); }
            catch (OperationCanceledException) { break; }
            retry = Math.Min(20, retry * 2);
        }
    }
}
