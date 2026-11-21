using System.Windows;

namespace WindowsDock;

internal enum CanvasAlignment { Left, Center, Right, Top, Middle, Bottom, HorizontalSpacing, VerticalSpacing }

internal static class DockCanvasEditing
{
    internal static Rect Bounds(DeskBoardItem item)
    {
        var center = DockCanvasGeometry.Center(item);
        var points = new[] { new Vector(-item.Width / 2, -item.Height / 2), new Vector(item.Width / 2, -item.Height / 2),
            new Vector(item.Width / 2, item.Height / 2), new Vector(-item.Width / 2, item.Height / 2) }
            .Select(point => center + DockCanvasGeometry.Rotate(point, item.Rotation)).ToArray();
        return new Rect(new Point(points.Min(point => point.X), points.Min(point => point.Y)),
            new Point(points.Max(point => point.X), points.Max(point => point.Y)));
    }

    internal static Rect Bounds(IEnumerable<DeskBoardItem> items)
    {
        var result = Rect.Empty;
        foreach (var item in items.Where(item => item.From == null))
            result.Union(Bounds(item));
        return result;
    }

    internal static bool IsLocked(DeskCanvas board, DeskBoardItem item) => item.Locked ||
        item.Frame is { } frame && board.Items.Any(parent => parent.Id == frame && parent.Locked) ||
        item.Group is { } group && board.Items.Any(member => member.Group == group && member.Locked);

    internal static HashSet<Guid> Selection(DeskCanvas board, IEnumerable<Guid> selected)
    {
        var ids = selected.ToHashSet();
        var groups = board.Items.Where(item => ids.Contains(item.Id) && item.Group != null).Select(item => item.Group).ToHashSet();
        ids.UnionWith(board.Items.Where(item => item.Group != null && groups.Contains(item.Group)).Select(item => item.Id));
        var frames = board.Items.Where(item => ids.Contains(item.Id) && item.Kind == DeskItemKind.Frame).Select(item => item.Id).ToHashSet();
        ids.UnionWith(board.Items.Where(item => item.Frame is { } frame && frames.Contains(frame)).Select(item => item.Id));
        return ids;
    }

    internal static DeskCanvas Move(DeskCanvas board, IEnumerable<Guid> selected, double dx, double dy)
    {
        if (!double.IsFinite(dx) || !double.IsFinite(dy))
            throw new ArgumentException("The move is invalid.");
        var ids = Selection(board, selected);
        return board with { Items = board.Items.Select(item =>
        {
            if (!ids.Contains(item.Id) || IsLocked(board, item))
                return item;
            var moved = item with { X = item.X + dx, Y = item.Y + dy };
            if (item.Kind != DeskItemKind.Frame && !(item.Frame is { } parent && ids.Contains(parent)))
                moved = moved with { Frame = board.Items.LastOrDefault(frame => frame.Kind == DeskItemKind.Frame &&
                    !frame.Locked && Bounds(frame).Contains(DockCanvasGeometry.Center(moved)))?.Id };
            return moved;
        }).ToArray() };
    }

    internal static (DeskCanvas Board, Guid[] Selected) Duplicate(DeskCanvas board, IEnumerable<Guid> selected)
    {
        var ids = Selection(board, selected);
        var originals = board.Items.Where(item => ids.Contains(item.Id) ||
            item.From is { } from && item.To is { } to && ids.Contains(from) && ids.Contains(to)).ToArray();
        var keys = originals.ToDictionary(item => item.Id, _ => Guid.NewGuid());
        var groups = originals.Where(item => item.Group != null).Select(item => item.Group!.Value).Distinct()
            .ToDictionary(id => id, _ => Guid.NewGuid());
        var copies = originals.Select(item => item with
        {
            Id = keys[item.Id], X = item.X + 28, Y = item.Y + 28, Locked = false,
            From = item.From is { } from ? keys.GetValueOrDefault(from, from) : null,
            To = item.To is { } to ? keys.GetValueOrDefault(to, to) : null,
            Group = item.Group is { } group ? groups[group] : null,
            Frame = item.Frame is { } frame ? keys.GetValueOrDefault(frame, frame) : null
        }).ToArray();
        return (board with { Items = [.. board.Items, .. copies] }, copies.Select(item => item.Id).ToArray());
    }

    internal static DeskCanvas Delete(DeskCanvas board, IEnumerable<Guid> selected)
    {
        var ids = Selection(board, selected);
        ids.ExceptWith(board.Items.Where(item => IsLocked(board, item)).Select(item => item.Id));
        return board with { Items = board.Items.Where(item => !ids.Contains(item.Id) &&
            !(item.From is { } from && ids.Contains(from)) && !(item.To is { } to && ids.Contains(to))).ToArray() };
    }

    internal static DeskCanvas Group(DeskCanvas board, IEnumerable<Guid> selected, bool ungroup = false)
    {
        var ids = Selection(board, selected);
        Guid? group = ungroup ? null : Guid.NewGuid();
        return board with { Items = board.Items.Select(item => ids.Contains(item.Id) && !IsLocked(board, item)
            ? item with { Group = group } : item).ToArray() };
    }

    internal static DeskCanvas Lock(DeskCanvas board, IEnumerable<Guid> selected, bool locked)
    {
        var ids = Selection(board, selected);
        if (!locked)
        {
            ids.UnionWith(board.Items.Where(item => ids.Contains(item.Id) && item.Frame != null).Select(item => item.Frame!.Value));
            ids = Selection(board, ids);
        }
        return board with { Items = board.Items.Select(item => ids.Contains(item.Id) ? item with { Locked = locked } : item).ToArray() };
    }

    internal static DeskCanvas FrameSelection(DeskCanvas board, IEnumerable<Guid> selected, string name)
    {
        var ids = Selection(board, selected);
        var items = board.Items.Where(item => ids.Contains(item.Id) && item.From == null && item.Kind != DeskItemKind.Frame && !IsLocked(board, item)).ToArray();
        var bounds = Bounds(items);
        if (bounds.IsEmpty)
            throw new ArgumentException("Select items to put in a frame.");
        var frame = DockCanvas.Create(DeskItemKind.Frame, bounds.Left - 24, bounds.Top - 42, DockDeskspaces.Label(name)) with
            { Width = bounds.Width + 48, Height = bounds.Height + 66 };
        var members = items.Select(item => item.Id).ToHashSet();
        return board with { Items = [frame, .. board.Items.Select(item => members.Contains(item.Id) ? item with { Frame = frame.Id } : item)] };
    }

    internal static DeskCanvas Align(DeskCanvas board, IEnumerable<Guid> selected, CanvasAlignment alignment)
    {
        var ids = Selection(board, selected);
        var items = board.Items.Where(item => ids.Contains(item.Id) && item.From == null && !IsLocked(board, item) &&
            !(item.Frame is { } frame && ids.Contains(frame))).ToArray();
        if (items.Length < 2)
            return board;
        var bounds = Bounds(items);
        var positions = new Dictionary<Guid, (double X, double Y)>();
        if (alignment is CanvasAlignment.HorizontalSpacing or CanvasAlignment.VerticalSpacing)
        {
            var horizontal = alignment == CanvasAlignment.HorizontalSpacing;
            var ordered = items.OrderBy(item => horizontal ? Bounds(item).Left : Bounds(item).Top).ToArray();
            var total = ordered.Sum(item => horizontal ? Bounds(item).Width : Bounds(item).Height);
            var gap = ((horizontal ? bounds.Width : bounds.Height) - total) / (ordered.Length - 1);
            var offset = horizontal ? bounds.Left : bounds.Top;
            foreach (var item in ordered)
            {
                var box = Bounds(item);
                positions[item.Id] = horizontal ? (item.X + offset - box.Left, item.Y) : (item.X, item.Y + offset - box.Top);
                offset += (horizontal ? box.Width : box.Height) + gap;
            }
        }
        else
            foreach (var item in items)
            {
                var box = Bounds(item);
                positions[item.Id] = alignment switch
                {
                    CanvasAlignment.Left => (item.X + bounds.Left - box.Left, item.Y),
                    CanvasAlignment.Center => (item.X + bounds.Left + (bounds.Width - box.Width) / 2 - box.Left, item.Y),
                    CanvasAlignment.Right => (item.X + bounds.Right - box.Right, item.Y),
                    CanvasAlignment.Top => (item.X, item.Y + bounds.Top - box.Top),
                    CanvasAlignment.Middle => (item.X, item.Y + bounds.Top + (bounds.Height - box.Height) / 2 - box.Top),
                    _ => (item.X, item.Y + bounds.Bottom - box.Bottom)
                };
            }
        foreach (var child in board.Items.Where(item => item.Frame != null && !IsLocked(board, item)))
            if (positions.TryGetValue(child.Frame!.Value, out var parentPosition))
            {
                var frame = board.Items.First(item => item.Id == child.Frame);
                positions[child.Id] = (child.X + parentPosition.X - frame.X, child.Y + parentPosition.Y - frame.Y);
            }
        return board with { Items = board.Items.Select(item => positions.TryGetValue(item.Id, out var point)
            ? item with { X = point.X, Y = point.Y } : item).ToArray() };
    }
}
