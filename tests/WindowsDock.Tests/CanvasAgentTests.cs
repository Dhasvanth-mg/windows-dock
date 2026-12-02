using System.IO;
using System.Text.Json;
using Xunit;

namespace WindowsDock.Tests;

[Collection("DockData")]
public sealed class CanvasAgentTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "dock-canvas-agents-" + Guid.NewGuid().ToString("N"));
    public CanvasAgentTests() => DockData.RootOverride = root;
    public void Dispose() { DockData.RootOverride = null; if (Directory.Exists(root)) Directory.Delete(root, true); }
    private static DeskCanvas Board(params DeskBoardItem[] items)
    {
        var board = DockDeskspaces.AddCanvas(null, "Agent board");
        DockDeskspaces.ChangeCanvas(null, board.Id, saved => saved with { Items = items });
        return DockDeskspaces.FindCanvas(null, board.Id)!;
    }
    private static DockAction Plan(DeskCanvas board, object[] operations)
    {
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(new { board = board.Id, revision = DockCanvasAgent.Revision(board), operations }));
        return DockActions.Plan("canvas_edit", json.RootElement);
    }

    [Fact]
    public async Task AReviewedBatchEditsAddsAndConnectsInOneUndoStep()
    {
        var idea = DockCanvas.Create(DeskItemKind.Sticky, 0, 0, "Old idea");
        var board = Board(idea);
        var action = Plan(board,
        [
            new { op = "update", target = idea.Id, text = "Revised idea", color = "#8BC6B1" },
            new { op = "add", key = "next", kind = "Rectangle", text = "Next step", x = 300, y = 0 },
            new { op = "add", kind = "Arrow", from = idea.Id.ToString(), to = "next", route = "Curved" }
        ]);
        Assert.Contains("Revised idea", action.Preview);
        Assert.Equal("Old idea", Assert.Single(DockDeskspaces.FindCanvas(null, board.Id)!.Items).Text);
        await action.Execute(CancellationToken.None);
        var saved = DockDeskspaces.FindCanvas(null, board.Id)!;
        Assert.Equal(3, saved.Items.Length);
        Assert.Equal(board.Undo!.Length + 1, saved.Undo!.Length);
        Assert.Equal("Revised idea", saved.Items.First(item => item.Id == idea.Id).Text);
        var link = Assert.Single(saved.Items, item => item.From != null);
        Assert.Contains(saved.Items, item => item.Id == link.To && item.Text == "Next step");
        Assert.Equal("Old idea", Assert.Single(DockDeskspaces.StepCanvasHistory(null, board.Id, false).Items).Text);
        Assert.Equal(3, DockDeskspaces.StepCanvasHistory(null, board.Id, true).Items.Length);
    }

    [Fact]
    public async Task AStaleProposalNeverOverwritesNewerCanvasEdits()
    {
        var idea = DockCanvas.Create(DeskItemKind.Sticky, 0, 0, "Original");
        var board = Board(idea);
        var action = Plan(board, [new { op = "update", target = idea.Id, text = "Agent proposal" }]);
        DockDeskspaces.ChangeCanvas(null, board.Id, saved => DockCanvasInteraction.EditText(saved, idea.Id, "Owner edit"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => action.Execute(CancellationToken.None));
        Assert.Equal("Owner edit", Assert.Single(DockDeskspaces.FindCanvas(null, board.Id)!.Items).Text);
        Assert.Throws<InvalidOperationException>(() => Plan(board, [new { op = "move", targets = new[] { idea.Id }, dx = 30, dy = 0 }]));
    }

    [Fact]
    public void AnInvalidLaterOperationLeavesTheEntireSavedBoardUntouched()
    {
        var idea = DockCanvas.Create(DeskItemKind.Sticky, 0, 0, "Keep");
        var board = Board(idea);
        Assert.Throws<ArgumentException>(() => Plan(board,
        [new { op = "update", target = idea.Id, text = "Never saved" }, new { op = "add", kind = "Rectangle", width = -50 }]));
        Assert.Equal(DockCanvasAgent.Revision(board), DockCanvasAgent.Revision(DockDeskspaces.FindCanvas(null, board.Id)!));
        Assert.Throws<ArgumentException>(() => Plan(board, [new { op = "update", target = Guid.NewGuid(), text = "Missing" }]));
        Assert.Throws<ArgumentException>(() => Plan(board, [new { op = "update", target = idea.Id, color = "#ZZZZZZ" }]));
    }

    [Fact]
    public void LockedFramesAndIncidentConnectorsCannotBeChangedIndirectly()
    {
        var one = DockCanvas.Create(DeskItemKind.Sticky, 0, 0, "Locked child");
        var two = DockCanvas.Create(DeskItemKind.Sticky, 300, 0, "Other");
        var board = Board(one, two);
        DockDeskspaces.ChangeCanvas(null, board.Id, saved => DockCanvasEditing.FrameSelection(saved, [one.Id], "Protected"));
        board = DockDeskspaces.FindCanvas(null, board.Id)!;
        var frame = board.Items.First(item => item.Kind == DeskItemKind.Frame);
        DockDeskspaces.ChangeCanvas(null, board.Id, saved => DockCanvasEditing.Lock(saved, [frame.Id], true));
        board = DockDeskspaces.FindCanvas(null, board.Id)!;
        Assert.Throws<ArgumentException>(() => Plan(board, [new { op = "update", target = one.Id, text = "Wrong" }]));
        Assert.Throws<ArgumentException>(() => Plan(board, [new { op = "add", kind = "Sticky", frame = frame.Id }]));
        var link = DockCanvas.Create(DeskItemKind.Arrow, 0, 0) with { From = one.Id, To = two.Id, Locked = true };
        DockDeskspaces.ChangeCanvas(null, board.Id, saved => saved with { Items = [.. saved.Items, link] });
        board = DockDeskspaces.FindCanvas(null, board.Id)!;
        Assert.Throws<ArgumentException>(() => Plan(board, [new { op = "delete", targets = new[] { two.Id } }]));
        Assert.Equal(4, DockDeskspaces.FindCanvas(null, board.Id)!.Items.Length);
    }

    [Fact]
    public async Task ReadingIsPagedAndContainsStableIdsAndTheCurrentRevision()
    {
        var board = Board(Enumerable.Range(0, 9).Select(index => DockCanvas.Create(DeskItemKind.Text, index * 250, 0,
            index + new string('a', 11900))).ToArray());
        var ids = new HashSet<Guid>();
        var offset = 0;
        while (true)
        {
            using var page = JsonDocument.Parse(DockMcp.ReadCanvases(board.Id.ToString(), offset));
            Assert.Equal(DockCanvasAgent.Revision(board), page.RootElement.GetProperty("revision").GetString());
            foreach (var item in page.RootElement.GetProperty("items").EnumerateArray())
            { Assert.True(ids.Add(item.GetProperty("id").GetGuid())); Assert.Equal(11901, item.GetProperty("text").GetString()!.Length); }
            if (page.RootElement.GetProperty("next_offset").ValueKind == JsonValueKind.Null) break;
            offset = page.RootElement.GetProperty("next_offset").GetInt32();
        }
        Assert.Equal(9, ids.Count);
        Assert.Contains("Agent board", DockMcp.ReadCanvases());
        await Task.CompletedTask;
    }

    [Fact]
    public async Task NativeAgentReadsAndProposesBoardEditsWithoutApplyingThem()
    {
        var item = DockCanvas.Create(DeskItemKind.Sticky, 0, 0, "Draft");
        var board = Board(item);
        var step = 0;
        var response = await DockAssistantTurn.RunAsync("casual", "Help edit the person's board.", [(true, "Change Draft to Reviewed on my board")],
            (_, turns, _) => Task.FromResult(step++ switch
            {
                0 => "{\"dock\":\"read\",\"tool\":\"canvas_list\"}",
                1 => JsonSerializer.Serialize(new { dock = "read", tool = "canvas_read", board = board.Id }),
                _ => JsonSerializer.Serialize(new { dock = "apply", actions = new[] { new { name = "canvas_edit", args = new
                { board = board.Id, revision = DockCanvasAgent.Revision(board), operations = new[] { new { op = "update", target = item.Id, text = "Reviewed" } } } } } })
            }), _ => { }, CancellationToken.None);
        var action = Assert.Single(response.Actions);
        Assert.Equal("Draft", DockDeskspaces.FindCanvas(null, board.Id)!.Items[0].Text);
        await action.Execute(CancellationToken.None);
        Assert.Equal("Reviewed", DockDeskspaces.FindCanvas(null, board.Id)!.Items[0].Text);
    }

    [Fact]
    public async Task DeskspaceBoardsSupportGroupedLayoutAndRenameWithoutChangingOtherBoards()
    {
        var other = Board(DockCanvas.Create(DeskItemKind.Sticky, 10, 20, "Keep"));
        var space = DockDeskspaces.Add("Design desk");
        var board = DockDeskspaces.AddCanvas(space.Id, "Layout");
        var one = DockCanvas.Create(DeskItemKind.Sticky, 0, 0, "One");
        var two = DockCanvas.Create(DeskItemKind.Rectangle, 300, 200, "Two");
        DockDeskspaces.ChangeCanvas(space.Id, board.Id, saved => saved with { Items = [one, two] });
        board = DockDeskspaces.FindCanvas(space.Id, board.Id)!;
        var action = Plan(board,
        [
            new { op = "group", targets = new[] { one.Id, two.Id } },
            new { op = "align", targets = new[] { one.Id, two.Id }, alignment = "Left" },
            new { op = "move", targets = new[] { one.Id }, dx = 25, dy = 10 },
            new { op = "rename", name = "Reviewed layout" }
        ]);
        await action.Execute(CancellationToken.None);
        var saved = DockDeskspaces.FindCanvas(space.Id, board.Id)!;
        Assert.Equal("Reviewed layout", saved.Name);
        Assert.All(saved.Items, item => Assert.Equal(25, item.X));
        Assert.Equal(saved.Items[0].Group, saved.Items[1].Group);
        Assert.Equal(DockCanvasAgent.Revision(other), DockCanvasAgent.Revision(DockDeskspaces.FindCanvas(null, other.Id)!));
        Assert.Equal("Layout", DockDeskspaces.StepCanvasHistory(space.Id, board.Id, false).Name);
    }

    [Fact]
    public void ConnectorsCannotAttachToOtherConnectors()
    {
        var one = DockCanvas.Create(DeskItemKind.Sticky, 0, 0);
        var two = DockCanvas.Create(DeskItemKind.Sticky, 300, 0);
        var link = DockCanvas.Create(DeskItemKind.Arrow, 0, 0) with { From = one.Id, To = two.Id };
        var board = Board(one, two, link);
        Assert.Throws<ArgumentException>(() => Plan(board, [new { op = "add", kind = "Arrow", from = link.Id, to = one.Id }]));
        Assert.Equal(3, DockDeskspaces.FindCanvas(null, board.Id)!.Items.Length);
    }

    [Fact]
    public async Task AgentsCanCreateAStandaloneBoardWithConnectedIdeas()
    {
        using var input = JsonDocument.Parse("""
            {"name":"New project","operations":[
              {"op":"add","key":"root","kind":"Ellipse","text":"Project","x":0,"y":0},
              {"op":"add","key":"step","kind":"Sticky","text":"Next action","x":300,"y":0},
              {"op":"add","kind":"Arrow","from":"root","to":"step","route":"Curved"}]}
            """);
        var action = DockActions.Plan("canvas_create", input.RootElement);
        Assert.Empty(DockDeskspaces.ListCanvases());
        await action.Execute(CancellationToken.None);
        var saved = Assert.Single(DockDeskspaces.ListCanvases());
        Assert.Null(saved.SpaceId); Assert.Equal(3, saved.Canvas.Items.Length);
        await Assert.ThrowsAsync<InvalidOperationException>(() => action.Execute(CancellationToken.None));
    }
}
