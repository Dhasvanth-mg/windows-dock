using System.IO;
using System.Text.Json;
using Xunit;

namespace WindowsDock.Tests;

[Collection("DockData")]
public sealed class CanvasChatTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "dock-board-chats-" + Guid.NewGuid().ToString("N"));
    public CanvasChatTests() => DockData.RootOverride = root;
    public void Dispose() { DockData.RootOverride = null; if (Directory.Exists(root)) Directory.Delete(root, true); }

    [Fact]
    public async Task TheLiveBoardAndSelectionReachTheModelAndAReviewedEditKeepsUndo()
    {
        var board = DockDeskspaces.AddCanvas(null, "Current board");
        var item = DockCanvas.Create(DeskItemKind.Sticky, 30, 40, "Original plan");
        DockDeskspaces.ChangeCanvas(null, board.Id, saved => saved with { Items = [item] });
        var context = CanvasAgentContext.Build(board.Id, [item.Id, item.Id, Guid.NewGuid()]);
        Assert.Contains(item.Id.ToString(), context); Assert.Contains("Original plan", context);
        DockDeskspaces.ChangeCanvas(null, board.Id, saved => saved with { Items = [item with { Text = "Owner changed the plan" }] });
        var fresh = CanvasAgentContext.Build(board.Id, [item.Id]);
        Assert.DoesNotContain("Original plan", fresh); Assert.Contains("Owner changed the plan", fresh);
        var revision = DockCanvasAgent.Revision(DockDeskspaces.FindCanvas(null, board.Id)!);
        var reply = await DockAssistantTurn.RunAsync("research", fresh, [(true, "Revise this note")],
            (instructions, _, _) =>
            {
                Assert.Contains(board.Id.ToString(), instructions); Assert.Contains(revision, instructions);
                return Task.FromResult(JsonSerializer.Serialize(new { dock = "apply", actions = new[] {
                    new { name = "canvas_edit", args = new { board = board.Id, revision, operations = new[] {
                        new { op = "update", target = item.Id, text = "Refined together" } } } } } }));
            }, _ => { }, default);
        Assert.Equal("Owner changed the plan", Assert.Single(DockDeskspaces.FindCanvas(null, board.Id)!.Items).Text);
        await Assert.Single(reply.Actions).Execute(default);
        Assert.Equal("Refined together", Assert.Single(DockDeskspaces.FindCanvas(null, board.Id)!.Items).Text);
        Assert.Equal("Owner changed the plan", Assert.Single(DockDeskspaces.StepCanvasHistory(null, board.Id, false).Items).Text);
        DockDeskspaces.RemoveCanvas(null, board.Id);
        Assert.Throws<InvalidOperationException>(() => CanvasAgentContext.Build(board.Id, []));
    }

    [Fact]
    public void CanvasHistorySurvivesStorageMovesAndBranchesWithoutChangingRegularChats()
    {
        var board = Guid.NewGuid(); var id = Guid.NewGuid();
        DockChats.Save(new(id, "casual", "Board discussion", DateTimeOffset.UtcNow,
            [new(true, "Map this"), new(false, "A plan")], Canvas: board));
        var ordinary = new SavedChat(Guid.NewGuid(), "casual", "Regular", DateTimeOffset.UtcNow, [new(true, "Hello")]);
        DockChats.Save(ordinary);
        Assert.Equal(board, DockChats.Branch(id, 1).Canvas);
        DockChats.ChooseFolder(Path.Combine(root, "library"));
        var loaded = DockChats.Load(); Assert.Equal(2, loaded.Count(chat => chat.Canvas == board));
        Assert.Null(loaded.Single(chat => chat.Id == ordinary.Id).Canvas);
        using var json = JsonDocument.Parse("{\"Id\":\"" + Guid.NewGuid() + "\",\"Persona\":\"casual\",\"Title\":\"Legacy\",\"Updated\":\"2026-12-01T00:00:00Z\",\"Turns\":[]}");
        Assert.Null(json.RootElement.Deserialize<SavedChat>()!.Canvas);
    }
}
