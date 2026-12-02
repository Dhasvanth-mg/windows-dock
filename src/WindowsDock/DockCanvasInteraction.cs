using System.Text.Json;
using System.Windows;

namespace WindowsDock;

internal sealed record CanvasClip(int Version, DeskBoardItem[] Items);

internal static class DockCanvasInteraction
{
    internal const string ClipboardFormat = "WindowsDock.Canvas.v1";
    private const int ClipboardLimit = 3_000_000;

    internal static bool CanEdit(DeskBoardItem item) => item.From == null && item.Kind is not
        (DeskItemKind.Image or DeskItemKind.Ink or DeskItemKind.Line or DeskItemKind.Arrow);

    internal static DeskCanvas EditText(DeskCanvas board, Guid id, string text)
    {
        var item = board.Items.FirstOrDefault(item => item.Id == id) ?? throw new ArgumentException("This item was removed.");
        if (!CanEdit(item) || DockCanvasEditing.IsLocked(board, item)) throw new ArgumentException("This item cannot be edited. Unlock it first if necessary.");
        if (text.Length > 12000) throw new ArgumentException("Keep item text under 12,000 characters.");
        if (item.Kind == DeskItemKind.Chart && DockCanvas.Chart(text).Length == 0)
            throw new ArgumentException("Add at least one label,value row.");
        return board with { Items = board.Items.Select(entry => entry.Id == id ? entry with { Text = text } : entry).ToArray() };
    }

    internal static string Copy(DeskCanvas board, IEnumerable<Guid> selected)
    {
        var ids = DockCanvasEditing.Selection(board, selected);
        var items = board.Items.Where(item => ids.Contains(item.Id) && item.From == null ||
            item.From is { } from && item.To is { } to && ids.Contains(from) && ids.Contains(to)).ToArray();
        var kept = items.Select(item => item.Id).ToHashSet();
        items = items.Select(item => item with
        {
            Frame = item.Frame is { } frame && kept.Contains(frame) ? frame : null
        }).ToArray();
        if (items.Length is < 1 or > 2000)
            throw new ArgumentException("Select between 1 and 2,000 canvas items to copy.");
        var json = JsonSerializer.Serialize(new CanvasClip(1, items));
        if (json.Length > ClipboardLimit) throw new ArgumentException("That selection is too large to copy. Use a board backup instead.");
        return json;
    }

    internal static (DeskCanvas Board, Guid[] Selected) Paste(DeskCanvas board, string json, Point center)
    {
        if (json.Length > ClipboardLimit || !double.IsFinite(center.X) || !double.IsFinite(center.Y))
            throw new ArgumentException("That copied canvas selection is invalid.");
        CanvasClip clip;
        try { clip = JsonSerializer.Deserialize<CanvasClip>(json) ?? throw new JsonException(); }
        catch (JsonException) { throw new ArgumentException("That copied canvas selection could not be read."); }
        if (clip.Version != 1 || clip.Items == null || clip.Items.Length is < 1 or > 2000 || board.Items.Length + clip.Items.Length > 5000)
            throw new ArgumentException("That selection is invalid or would exceed 5,000 items on this board.");
        DockCanvasArchive.Validate(new(Guid.NewGuid(), "Clipboard", clip.Items));
        if (clip.Items.Any(item => item.Image is { } image && (image.Length != 64 || !image.All(Uri.IsHexDigit))))
            throw new ArgumentException("That copied picture reference is invalid.");
        var bounds = DockCanvasEditing.Bounds(clip.Items);
        if (bounds.IsEmpty) throw new ArgumentException("Copy at least one shape with its connectors.");
        var dx = center.X - (bounds.Left + bounds.Width / 2);
        var dy = center.Y - (bounds.Top + bounds.Height / 2);
        var keys = clip.Items.ToDictionary(item => item.Id, _ => Guid.NewGuid());
        var groups = clip.Items.Where(item => item.Group != null).Select(item => item.Group!.Value).Distinct()
            .ToDictionary(id => id, _ => Guid.NewGuid());
        var copies = clip.Items.Select(item => item with
        {
            Id = keys[item.Id], X = item.X + dx, Y = item.Y + dy, Locked = false,
            From = item.From is { } from ? keys[from] : null,
            To = item.To is { } to ? keys[to] : null,
            Frame = item.Frame is { } frame ? keys[frame] : null,
            Group = item.Group is { } group ? groups[group] : null
        }).ToArray();
        var result = board with { Items = [.. board.Items, .. copies] };
        DockCanvasArchive.Validate(result);
        return (result, copies.Select(item => item.Id).ToArray());
    }

    internal static DeskBoardItem[] Search(DeskCanvas board, string query)
    {
        var words = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0) return [];
        return board.Items.Where(item => item.From == null && words.All(word =>
            (item.Text + " " + item.Kind).Contains(word, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(item => item.Text.Equals(query.Trim(), StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(item => item.Text.StartsWith(query.Trim(), StringComparison.OrdinalIgnoreCase)).Take(100).ToArray();
    }

    internal static (DeskCanvas Board, Guid Selected) Branch(DeskCanvas board, Guid source, bool sibling)
    {
        var selected = board.Items.FirstOrDefault(item => item.Id == source) ?? throw new ArgumentException("Select an idea first.");
        if (selected.From != null || selected.Kind is not (DeskItemKind.Sticky or DeskItemKind.Text or DeskItemKind.Rectangle or DeskItemKind.Ellipse or DeskItemKind.Diamond))
            throw new ArgumentException("Select a note, text box or shape to add an idea.");
        if (DockCanvasEditing.IsLocked(board, selected)) throw new ArgumentException("Unlock this idea before adding a branch.");
        var parent = sibling ? board.Items.FirstOrDefault(item => item.Id == board.Items.FirstOrDefault(link => link.To == source)?.From) : selected;
        if (parent == null) throw new ArgumentException("This idea has no parent. Press Tab to add its first branch.");
        if (parent.From != null || parent.Kind is not (DeskItemKind.Sticky or DeskItemKind.Text or DeskItemKind.Rectangle or DeskItemKind.Ellipse or DeskItemKind.Diamond))
            throw new ArgumentException("Select a note, text box or shape to add an idea.");
        var children = board.Items.Where(link => link.From == parent.Id && link.To != null).Select(link => link.To).ToHashSet();
        var last = board.Items.Where(item => children.Contains(item.Id)).Select(item => DockCanvasEditing.Bounds(item).Bottom).DefaultIfEmpty(parent.Y - 32).Max();
        var node = DockCanvas.Create(selected.Kind, parent.X + parent.Width + 100, last + 32, "New idea") with
        {
            Width = Math.Clamp(selected.Width, 140, 360), Height = Math.Clamp(selected.Height, 72, 220),
            Color = selected.Color, Fill = selected.Fill, BorderColor = selected.BorderColor, BorderWidth = selected.BorderWidth
        };
        for (var attempt = 0; attempt < 500 && board.Items.Any(item => item.From == null && item.Kind != DeskItemKind.Frame &&
                 DockCanvasEditing.Bounds(item).IntersectsWith(DockCanvasEditing.Bounds(node))); attempt++)
            node = node with { Y = node.Y + node.Height + 32 };
        var link = DockCanvas.Create(DeskItemKind.Arrow, 0, 0) with
        {
            From = parent.Id, To = node.Id, Route = DeskRoute.Curved, Heads = DeskHeads.None,
            FromAnchor = DeskAnchor.Right, ToAnchor = DeskAnchor.Left, Color = selected.Color
        };
        if (board.Items.Length > 4998) throw new ArgumentException("This board has reached its item limit.");
        return (board with { Items = [.. board.Items, node, link] }, node.Id);
    }
}
