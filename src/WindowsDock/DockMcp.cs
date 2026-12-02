using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace WindowsDock;

internal static class DockMcp
{
    internal static int Run()
    {
        var options = new McpServerOptions
        {
            ServerInfo = new Implementation { Name = "Windows Dock", Version = "1.0" },
            ToolCollection =
            [
                McpServerTool.Create(DockActions.StatusAsync, new McpServerToolCreateOptions
                {
                    Name = "dock_status",
                    Description = "Read Windows Dock volume, media outputs and presets, focus timer, radio states, widget layout, and sign-in startup.",
                    ReadOnly = true
                }),
                McpServerTool.Create(ApplyAsync, new McpServerToolCreateOptions
                {
                    Name = "dock_action",
                    Description = "Request an app or Windows control change. The user reviews the exact change on their Windows desktop before it runs. "
                        + "Pass the action name and a JSON object as the arguments.\n" + DockActions.ArgumentsGuide,
                    ReadOnly = false
                }),
                McpServerTool.Create(LookupAsync, new McpServerToolCreateOptions
                {
                    Name = "dock_lookup",
                    Description = "Read context through an enabled coding-role MCP connection. Use dock_lookup_sources to find its source ID. The user approves each external lookup.",
                    ReadOnly = true
                }),
                McpServerTool.Create(LookupSources, new McpServerToolCreateOptions
                {
                    Name = "dock_lookup_sources",
                    Description = "List enabled lookup source IDs, labels, and tool names for the coding role.",
                    ReadOnly = true
                }),
                McpServerTool.Create(ReadSkills, new McpServerToolCreateOptions
                {
                    Name = "dock_skills",
                    Description = "List reusable skills assigned to the coding agent, or read one by its exact name. To create or update a skill, use dock_action with skill_save and the full instructions and role assignments.",
                    ReadOnly = true
                }),
                McpServerTool.Create(ReadCanvases, new McpServerToolCreateOptions
                {
                    Name = "dock_canvases",
                    Description = "List standalone and deskspace canvas boards, or read one by board UUID and optional offset. Reads return a revision, item IDs and next_offset. Use dock_action canvas_edit with that revision to propose undoable board edits. Locked items are protected.",
                    ReadOnly = true
                })
            ]
        };
        var transport = new StreamServerTransport(Console.OpenStandardInput(), Console.OpenStandardOutput());
        var server = McpServer.Create(transport, options);
        try { server.RunAsync().GetAwaiter().GetResult(); }
        finally { server.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
        return 0;

        async Task<string> ApplyAsync(string action, JsonElement arguments, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                var planned = DockActions.Plan(action, arguments);
                if (!Confirm(planned.Preview + "\n\nAllow this change?"))
                    return "The user did not approve the change.";
                token.ThrowIfCancellationRequested();
                return await planned.Execute(token);
            }
            catch (Exception error) when (DockActions.IsActionError(error))
            {
                DockLog.Write("mcp", "dock_action failed", error);
                return $"The change could not be confirmed. {error.Message}";
            }
        }
    }

    internal static string ReadSkills(string? name = null) => string.IsNullOrWhiteSpace(name)
        ? AssistantSkills.Catalog("coding") : AssistantSkills.Markdown(AssistantSkills.Read("coding", name));

    internal static string ReadCanvases(string? board = null, int offset = 0) => string.IsNullOrWhiteSpace(board)
        ? DockCanvasAgent.List() : DockCanvasAgent.Read(board, offset);

    private static string LookupSources() => JsonSerializer.Serialize(AssistantConnections.Active("coding")
        .Select(connection => new { id = connection.Id, label = connection.Label, tool = connection.Tool }));

    private static async Task<string> LookupAsync(string source, string query, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var connection = AssistantConnections.Active("coding").FirstOrDefault(item => item.Id == source) ??
            throw new McpException("This lookup is unavailable for external coding agents.");
        // A lookup sends text to an outside service and can use the user's GitHub token, so it needs the same
        // desktop approval as a change.
        var shown = query.Length > 200 ? query[..200] + "…" : query;
        if (!Confirm($"Look up “{shown}” through {connection.Label}?\n\nThe text is sent to that service" +
            (source == "github" ? " using your GitHub token." : ".") + "\n\nAllow this lookup?"))
            throw new McpException("The user did not approve the lookup.");
        try { return (await AssistantConnections.FetchAsync("coding", source, query, token)).Text; }
        catch (Exception error) when (DockActions.IsActionError(error))
        {
            DockLog.Write("mcp", "dock_lookup failed", error);
            throw new McpException(error.Message);
        }
    }

    internal static bool Confirm(string text) => MessageBoxW(0, text, "Windows Dock · External agent request",
        0x00000004 | 0x00000100 | 0x00002000 | 0x00010000 | 0x00040000) == 6;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int MessageBoxW(nint owner, string text, string caption, uint type);
}
