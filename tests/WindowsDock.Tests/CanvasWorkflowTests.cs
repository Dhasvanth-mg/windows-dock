using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Xunit;

namespace WindowsDock.Tests;

[Collection("DockData")]
public sealed class CanvasWorkflowTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "dock-canvas-workflows-" + Guid.NewGuid().ToString("N"));
    public CanvasWorkflowTests() => DockData.RootOverride = root;
    public void Dispose()
    {
        DockData.RootOverride = null;
        if (Directory.Exists(root)) Directory.Delete(root, true);
    }

    [Fact]
    public void GroupDuplicationRemapsItsInternalConnectorsAndFrame()
    {
        var left = DockCanvas.Create(DeskItemKind.Sticky, -120, 30, "Plan");
        var right = DockCanvas.Create(DeskItemKind.Rectangle, 220, 30, "Build");
        var arrow = DockCanvas.Create(DeskItemKind.Arrow, 0, 0) with { From = left.Id, To = right.Id };
        var board = new DeskCanvas(Guid.NewGuid(), "Planning", [left, right, arrow]);
        board = DockCanvasEditing.Group(board, [left.Id, right.Id]);
        board = DockCanvasEditing.FrameSelection(board, [left.Id], "Work");
        var frame = Assert.Single(board.Items, item => item.Kind == DeskItemKind.Frame);
        var duplicate = DockCanvasEditing.Duplicate(board, [frame.Id]);
        var added = duplicate.Board.Items.Where(item => !board.Items.Any(original => original.Id == item.Id)).ToArray();
        var copiedFrame = Assert.Single(added, item => item.Kind == DeskItemKind.Frame);
        var copiedArrow = Assert.Single(added, item => item.From != null);
        Assert.Contains(added, item => item.Id == copiedArrow.From);
        Assert.Contains(added, item => item.Id == copiedArrow.To);
        Assert.All(added.Where(item => item.Frame != null), item => Assert.Equal(copiedFrame.Id, item.Frame));
        Assert.NotEqual(left.Id, copiedArrow.From);
        var moved = DockCanvasEditing.Move(duplicate.Board, [copiedFrame.Id], 30, 40);
        Assert.Equal(copiedFrame.X + 30, moved.Items.First(item => item.Id == copiedFrame.Id).X);
        Assert.Equal(left.X, moved.Items.First(item => item.Id == left.Id).X);
    }

    [Fact]
    public void LockedFramesProtectContentsFromMovingAndDeletion()
    {
        var sticky = DockCanvas.Create(DeskItemKind.Sticky, 0, 0);
        var board = DockCanvasEditing.FrameSelection(new(Guid.NewGuid(), "Locked", [sticky]), [sticky.Id], "Keep");
        var frame = board.Items.First(item => item.Kind == DeskItemKind.Frame);
        board = DockCanvasEditing.Lock(board, [frame.Id], true);
        var moved = DockCanvasEditing.Move(board, [sticky.Id], 500, 200);
        Assert.Equal(sticky.X, moved.Items.First(item => item.Id == sticky.Id).X);
        Assert.Equal(2, DockCanvasEditing.Delete(board, [frame.Id]).Items.Length);
        board = DockCanvasEditing.Lock(board, [sticky.Id], false);
        Assert.All(board.Items, item => Assert.False(DockCanvasEditing.IsLocked(board, item)));
        Assert.Empty(DockCanvasEditing.Delete(board, [frame.Id]).Items);
    }

    [Fact]
    public void AlignmentUsesRotatedBounds()
    {
        var first = DockCanvas.Create(DeskItemKind.Rectangle, -150, -80) with { Rotation = 45 };
        var second = DockCanvas.Create(DeskItemKind.Sticky, 200, 120);
        var aligned = DockCanvasEditing.Align(new(Guid.NewGuid(), "Align", [first, second]), [first.Id, second.Id], CanvasAlignment.Left);
        Assert.Equal(DockCanvasEditing.Bounds(aligned.Items[0]).Left, DockCanvasEditing.Bounds(aligned.Items[1]).Left, 6);
    }

    [Fact]
    public void UndoRedoAndVersionRecoverySurviveStorageReload()
    {
        var board = DockDeskspaces.AddCanvas(null, "History");
        var sticky = DockCanvas.Create(DeskItemKind.Sticky, 10, 20, "Original");
        DockDeskspaces.ChangeCanvas(null, board.Id, current => current with { Items = [sticky] });
        DockDeskspaces.ChangeCanvas(null, board.Id, current => DockCanvasEditing.Move(current, [sticky.Id], 100, 0));
        Assert.Equal(110, DockDeskspaces.FindCanvas(null, board.Id)!.Items[0].X);
        var undone = DockDeskspaces.StepCanvasHistory(null, board.Id, false);
        Assert.Equal(10, undone.Items[0].X);
        Assert.Equal(110, DockDeskspaces.StepCanvasHistory(null, board.Id, true).Items[0].X);
        var reloaded = DockDeskspaces.FindCanvas(null, board.Id)!;
        var original = reloaded.Undo!.First(version => version.Items.Length == 1 && version.Items[0].X == 10);
        DockDeskspaces.ChangeCanvas(null, board.Id, current => DockCanvasHistory.Restore(current, original.Id));
        Assert.Equal(10, DockDeskspaces.FindCanvas(null, board.Id)!.Items[0].X);
        Assert.Equal(110, DockDeskspaces.StepCanvasHistory(null, board.Id, false).Items[0].X);
    }

    [Fact]
    public void EditableBackupIncludesImagesAndImportsIndependently()
    {
        var image = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jwtkAAAAASUVORK5CYII=");
        var hash = Convert.ToHexString(SHA256.HashData(image));
        DockData.Write(Path.Combine("desk-images", hash + ".png"), path => File.WriteAllBytes(path, image));
        var board = DockDeskspaces.AddCanvas(null, "Pictures");
        DockDeskspaces.ChangeCanvas(null, board.Id, current => current with { Items = [DockCanvas.Create(DeskItemKind.Image, 4, 5, image: hash)] });
        var path = Path.Combine(root, "board.dockboard");
        DockCanvasArchive.Export(DockDeskspaces.FindCanvas(null, board.Id)!, path);
        var copy = DockCanvasArchive.Import(path);
        Assert.NotEqual(board.Id, copy.Id);
        Assert.Equal(hash, Assert.Single(copy.Items).Image);
        Assert.Equal(image, File.ReadAllBytes(DockData.FilePath(Path.Combine("desk-images", hash + ".png"))));
        Assert.Equal(2, DockDeskspaces.ListCanvases().Length);
    }

    [Fact]
    public void InvalidBackupDoesNotCreateOrChangeAnyBoard()
    {
        var existing = DockDeskspaces.AddCanvas(null, "Existing");
        var path = Path.Combine(root, "broken.dockboard");
        Directory.CreateDirectory(root);
        using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
        using (var stream = zip.CreateEntry("board.json").Open())
            JsonSerializer.Serialize(stream, new CanvasBackup(1, new(Guid.NewGuid(), "Invalid", [DockCanvas.Create(DeskItemKind.Text, double.NaN, 0)])),
                new JsonSerializerOptions { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals });
        Assert.ThrowsAny<Exception>(() => DockCanvasArchive.Import(path));
        Assert.Equal(existing.Id, Assert.Single(DockDeskspaces.ListCanvases()).Canvas.Id);
    }

    [Fact]
    public void RemovingProjectLinksPreservesOriginalResources()
    {
        var board = DockDeskspaces.AddCanvas(null, "Independent");
        var person = DockDeskspaces.SavePerson(null, "Rae", "Project contact");
        var project = DockProjects.Add("Design");
        var link = new ProjectResource(ProjectResourceKind.Canvas, board.Id.ToString("D"), board.Name);
        DockProjects.Link(project.Id, link);
        DockProjects.Link(project.Id, link);
        DockProjects.Link(project.Id, new(ProjectResourceKind.Contact, person.Id.ToString("D"), person.Name));
        Assert.Equal(2, DockProjects.Load().Single().Links.Length);
        DockProjects.Unlink(project.Id, link);
        DockProjects.Remove(project.Id);
        Assert.Equal(board.Id, Assert.Single(DockDeskspaces.ListCanvases()).Canvas.Id);
        Assert.Equal(person.Id, Assert.Single(DockDeskspaces.People()).Id);
    }

    [Fact]
    public void InterruptedJobsKeepTheirOutputAndCheckpoints()
    {
        var job = new DockJob(Guid.NewGuid(), "writing", "Draft", null, DateTimeOffset.UtcNow, DockJobStatus.Running, int.MaxValue, "Saved partial draft");
        job = DockJobs.Checkpoint(job, "Draft", "Introduction complete", "10000000-0000-4000-8000-000000000001");
        var interrupted = Assert.Single(DockJobs.Load());
        Assert.Equal(DockJobStatus.Interrupted, interrupted.Status);
        Assert.Equal("Saved partial draft", interrupted.Result);
        Assert.Equal(job.Session, interrupted.Session);
        Assert.Equal("Introduction complete", Assert.Single(interrupted.Checkpoints!).Detail);
        var resumed = interrupted with { Worker = Environment.ProcessId, Started = DateTimeOffset.UtcNow, Status = DockJobStatus.Running };
        DockJobs.Claim(resumed);
        Assert.Throws<InvalidOperationException>(() => DockJobs.Claim(resumed));
    }

    [Fact]
    public void AProviderCheckpointRetainsTheFullDraftForResumption()
    {
        var draft = new string('a', 12000);
        var job = new DockJob(Guid.NewGuid(), "writing", "Prepare a draft", null, DateTimeOffset.UtcNow,
            DockJobStatus.Running, int.MaxValue, "");
        DockJobs.Checkpoint(job, "Provider response", draft);
        var interrupted = Assert.Single(DockJobs.Load());
        Assert.Equal(DockJobStatus.Interrupted, interrupted.Status);
        Assert.Equal(draft, interrupted.Result);
        Assert.Equal(4000, Assert.Single(interrupted.Checkpoints!).Detail.Length);
    }
}
