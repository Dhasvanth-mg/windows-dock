using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace WindowsDock;

internal sealed record CanvasBackup(int Version, DeskCanvas Board);

internal static class DockCanvasArchive
{
    private const int MaxBytes = 64 * 1024 * 1024;

    internal static void Export(DeskCanvas board, string path)
    {
        using var file = new FileStream(path, FileMode.CreateNew);
        using var zip = new ZipArchive(file, ZipArchiveMode.Create);
        using (var json = zip.CreateEntry("board.json").Open())
            JsonSerializer.Serialize(json, new CanvasBackup(1, board with { Undo = null, Redo = null }));
        foreach (var image in board.Items.Select(item => item.Image).OfType<string>().Distinct())
        {
            var bytes = ReadImage(image);
            using var output = zip.CreateEntry("images/" + image + ".png").Open();
            output.Write(bytes);
        }
    }

    internal static DeskCanvas Import(string path)
    {
        using var file = File.OpenRead(path);
        if (file.Length > MaxBytes)
            throw new ArgumentException("Choose a board backup smaller than 64 MB.");
        using var zip = new ZipArchive(file, ZipArchiveMode.Read);
        if (zip.Entries.Count > 1000 || zip.Entries.Sum(entry => entry.Length) > MaxBytes)
            throw new ArgumentException("The board backup is too large.");
        var header = zip.GetEntry("board.json") ?? throw new ArgumentException("This isn't a board backup.");
        if (header.Length > 4 * 1024 * 1024)
            throw new ArgumentException("This board has too much content to import.");
        var headerBytes = ReadEntry(header, 4 * 1024 * 1024);
        var backup = JsonSerializer.Deserialize<CanvasBackup>(headerBytes) ?? throw new ArgumentException("The backup is empty.");
        if (backup.Version != 1 || backup.Board == null)
            throw new ArgumentException("This board backup version isn't supported.");
        Validate(backup.Board);
        var images = new Dictionary<string, byte[]>();
        var read = headerBytes.Length;
        foreach (var id in backup.Board.Items.Select(item => item.Image).OfType<string>().Distinct())
        {
            if (id.Length != 64 || !id.All(Uri.IsHexDigit))
                throw new ArgumentException("The backup has an invalid image reference.");
            var entry = zip.GetEntry("images/" + id + ".png") ?? throw new ArgumentException("A board picture is missing.");
            if (entry.Length > 16 * 1024 * 1024)
                throw new ArgumentException("A board picture is too large.");
            var bytes = ReadEntry(entry, Math.Min(16 * 1024 * 1024, MaxBytes - read));
            read += bytes.Length;
            if (!Convert.ToHexString(SHA256.HashData(bytes)).Equals(id, StringComparison.OrdinalIgnoreCase) || bytes.Length < 24 ||
                !bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
                throw new ArgumentException("A board picture failed verification.");
            var width = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4));
            var height = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4));
            if (width is < 1 or > 2400 || height is < 1 or > 2400)
                throw new ArgumentException("A board picture has unsupported dimensions.");
            images.Add(id, bytes);
        }
        foreach (var (id, bytes) in images)
            DockData.Write(Path.Combine("desk-images", id + ".png"), target => File.WriteAllBytes(target, bytes));
        return DockDeskspaces.ImportCanvas(backup.Board with { Id = Guid.NewGuid(), Undo = [], Redo = [] });
    }

    internal static void Validate(DeskCanvas board)
    {
        _ = DockDeskspaces.Label(board.Name);
        if (board.Items == null || board.Items.Length > 5000 || board.Items.Any(item => item == null) ||
            board.Items.Select(item => item.Id).Distinct().Count() != board.Items.Length)
            throw new ArgumentException("The backup has invalid board items.");
        var ids = board.Items.Select(item => item.Id).ToHashSet();
        foreach (var item in board.Items)
            if (!Enum.IsDefined(item.Kind) || !double.IsFinite(item.X) || !double.IsFinite(item.Y) || !double.IsFinite(item.Rotation) ||
                !double.IsFinite(item.Width) || !double.IsFinite(item.Height) || item.Width is <= 0 or > 100000 || item.Height is <= 0 or > 100000 ||
                Math.Abs(item.X) > 10000000 || Math.Abs(item.Y) > 10000000 || item.Text == null || item.Text.Length > 12000 ||
                item.Color == null || !DockCanvasGeometry.IsColor(item.Color) || !Enum.IsDefined(item.Route) || !Enum.IsDefined(item.Stroke) ||
                !double.IsFinite(item.BorderWidth) || item.BorderWidth is < 0 or > 16 ||
                item.Vertices?.Any(point => !double.IsFinite(point.X) || !double.IsFinite(point.Y)) == true ||
                item.From is { } from && !ids.Contains(from) || item.To is { } to && !ids.Contains(to) ||
                item.Frame is { } frame && !board.Items.Any(parent => parent.Id == frame && parent.Kind == DeskItemKind.Frame))
                throw new ArgumentException("The backup contains an invalid item or connector.");
    }

    private static byte[] ReadImage(string id)
    {
        if (id.Length != 64 || !id.All(Uri.IsHexDigit))
            throw new ArgumentException("The board has an invalid picture reference.");
        return File.ReadAllBytes(DockData.FilePath(Path.Combine("desk-images", id + ".png")));
    }

    private static byte[] ReadEntry(ZipArchiveEntry entry, int limit)
    {
        using var input = entry.Open();
        using var bytes = new MemoryStream();
        var buffer = new byte[8192];
        int count;
        while ((count = input.Read(buffer)) != 0)
        {
            if (bytes.Length + count > limit)
                throw new ArgumentException("The expanded board backup is too large.");
            bytes.Write(buffer, 0, count);
        }
        return bytes.ToArray();
    }
}
