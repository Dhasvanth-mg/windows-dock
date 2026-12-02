using System.Text.Json;
using System.Windows;
using Xunit;

namespace WindowsDock.Tests;

public sealed class CanvasInteractionTests
{
    [Fact]
    public void CopyBetweenBoardsRemapsGroupsFramesAndInternalLinks()
    {
        var one = DockCanvas.Create(DeskItemKind.Sticky, -50, 30, "Plan");
        var two = DockCanvas.Create(DeskItemKind.Ellipse, 220, 60, "Build") with { Rotation = 30, Fill = "#8BC6B1" };
        var link = DockCanvas.Create(DeskItemKind.Arrow, 0, 0) with { From = one.Id, To = two.Id, Route = DeskRoute.Curved };
        var board = DockCanvasEditing.Group(new(Guid.NewGuid(), "Source", [one, two, link]), [one.Id, two.Id]);
        board = DockCanvasEditing.FrameSelection(board, [one.Id], "Project");
        var frame = board.Items.First(item => item.Kind == DeskItemKind.Frame);
        var clipboard = DockCanvasInteraction.Copy(board, [frame.Id]);
        var result = DockCanvasInteraction.Paste(new(Guid.NewGuid(), "Target", []), clipboard, new Point(500, 300));
        Assert.Equal(4, result.Board.Items.Length);
        var copiedFrame = result.Board.Items.First(item => item.Kind == DeskItemKind.Frame);
        var copiedLink = result.Board.Items.First(item => item.From != null);
        Assert.All(result.Board.Items, item => Assert.DoesNotContain(board.Items, original => original.Id == item.Id));
        Assert.All(result.Board.Items.Where(item => item.Frame != null), item => Assert.Equal(copiedFrame.Id, item.Frame));
        Assert.Contains(result.Board.Items, item => item.Id == copiedLink.From);
        Assert.Contains(result.Board.Items, item => item.Id == copiedLink.To);
        var bounds = DockCanvasEditing.Bounds(result.Board.Items);
        Assert.Equal(500, bounds.Left + bounds.Width / 2, 5);
        Assert.Equal(300, bounds.Top + bounds.Height / 2, 5);
        Assert.Equal(30, result.Board.Items.First(item => item.Kind == DeskItemKind.Ellipse).Rotation);
        Assert.Equal(result.Board.Items.Length, result.Selected.Length);
    }

    [Fact]
    public void CopyingOnlyAFrameChildDropsItsExternalParentAndConnectors()
    {
        var one = DockCanvas.Create(DeskItemKind.Sticky, 0, 0);
        var two = DockCanvas.Create(DeskItemKind.Sticky, 300, 0);
        var board = DockCanvasEditing.FrameSelection(new(Guid.NewGuid(), "Source", [one, two]), [one.Id], "Frame");
        board = board with { Items = [.. board.Items, DockCanvas.Create(DeskItemKind.Arrow, 0, 0) with { From = one.Id, To = two.Id }] };
        var result = DockCanvasInteraction.Paste(new(Guid.NewGuid(), "Target", []), DockCanvasInteraction.Copy(board, [one.Id]), new Point());
        Assert.Null(Assert.Single(result.Board.Items).Frame);
        Assert.Equal(one.Text, result.Board.Items[0].Text);
    }

    [Fact]
    public void InvalidClipboardAndPictureReferencesCannotChangeTheBoard()
    {
        var original = new DeskCanvas(Guid.NewGuid(), "Keep", [DockCanvas.Create(DeskItemKind.Sticky, 0, 0)]);
        var badPicture = DockCanvas.Create(DeskItemKind.Image, 0, 0, image: "../../outside");
        var dangling = DockCanvas.Create(DeskItemKind.Arrow, 0, 0) with { From = Guid.NewGuid(), To = Guid.NewGuid() };
        foreach (var input in new[] { "not-json", JsonSerializer.Serialize(new CanvasClip(2, original.Items)),
            JsonSerializer.Serialize(new CanvasClip(1, [badPicture])), JsonSerializer.Serialize(new CanvasClip(1, [dangling])) })
            Assert.Throws<ArgumentException>(() => DockCanvasInteraction.Paste(original, input, new Point()));
        Assert.Single(original.Items);
        Assert.Throws<ArgumentException>(() => DockCanvasInteraction.Paste(original,
            DockCanvasInteraction.Copy(original, [original.Items[0].Id]), new Point(double.NaN, 0)));
    }

    [Fact]
    public void MindMapChildrenAndSiblingsShareTheRightParentWithoutOverlapping()
    {
        var root = DockCanvas.Create(DeskItemKind.Ellipse, 0, 0, "Project");
        var board = new DeskCanvas(Guid.NewGuid(), "Ideas", [root]);
        var first = DockCanvasInteraction.Branch(board, root.Id, false);
        var second = DockCanvasInteraction.Branch(first.Board, first.Selected, true);
        var child = second.Board.Items.First(item => item.Id == first.Selected);
        var sibling = second.Board.Items.First(item => item.Id == second.Selected);
        Assert.False(DockCanvasEditing.Bounds(child).IntersectsWith(DockCanvasEditing.Bounds(sibling)));
        Assert.All(second.Board.Items.Where(item => item.From != null), link => Assert.Equal(root.Id, link.From));
        Assert.All(second.Board.Items.Where(item => item.From != null), link => Assert.Equal(DeskRoute.Curved, link.Route));
        Assert.Throws<ArgumentException>(() => DockCanvasInteraction.Branch(board, root.Id, true));
        var locked = DockCanvasEditing.Lock(board, [root.Id], true);
        Assert.Throws<ArgumentException>(() => DockCanvasInteraction.Branch(locked, root.Id, false));
    }

    [Fact]
    public void TextEditsAndBranchesCanBeUndoneWithoutChangingOtherItems()
    {
        var root = DockCanvas.Create(DeskItemKind.Sticky, 0, 0, "Original");
        var board = new DeskCanvas(Guid.NewGuid(), "Ideas", [root]);
        var edited = DockCanvasHistory.Record(board, DockCanvasInteraction.EditText(board, root.Id, "Revised\nWith detail"));
        var branched = DockCanvasHistory.Record(edited, DockCanvasInteraction.Branch(edited, root.Id, false).Board);
        Assert.Equal(3, branched.Items.Length);
        var undone = DockCanvasHistory.Undo(branched);
        Assert.Equal("Revised\nWith detail", Assert.Single(undone.Items).Text);
        Assert.Equal("Original", Assert.Single(DockCanvasHistory.Undo(undone).Items).Text);
        Assert.Equal(3, DockCanvasHistory.Redo(undone).Items.Length);
        Assert.Throws<ArgumentException>(() => DockCanvasInteraction.EditText(DockCanvasEditing.Lock(board, [root.Id], true), root.Id, "Changed"));
    }

    [Fact]
    public void SearchFindsAllWordsInTextAndKindAndPrioritizesExactMatches()
    {
        var longer = DockCanvas.Create(DeskItemKind.Sticky, 0, 0, "Launch the release next week");
        var exact = DockCanvas.Create(DeskItemKind.Text, 300, 0, "Launch");
        var frame = DockCanvas.Create(DeskItemKind.Frame, 0, 0, "Design review");
        var board = new DeskCanvas(Guid.NewGuid(), "Search", [longer, exact, frame]);
        Assert.Equal(exact.Id, DockCanvasInteraction.Search(board, "launch")[0].Id);
        Assert.Equal(longer.Id, Assert.Single(DockCanvasInteraction.Search(board, "RELEASE sticky")).Id);
        Assert.Equal(frame.Id, Assert.Single(DockCanvasInteraction.Search(board, "review frame")).Id);
        Assert.Empty(DockCanvasInteraction.Search(board, "  "));
        Assert.Empty(DockCanvasInteraction.Search(board, "nonexistent"));
    }
}
