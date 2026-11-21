namespace WindowsDock;

internal static class DockCanvasHistory
{
    private const int Limit = 24;

    private static CanvasRevision Snapshot(DeskCanvas board) => new(Guid.NewGuid(), DateTimeOffset.UtcNow, board.Name, board.Items);

    internal static DeskCanvas Record(DeskCanvas before, DeskCanvas after)
    {
        if (before.Name == after.Name && before.Items.SequenceEqual(after.Items))
            return before;
        return after with { Id = before.Id, Undo = [Snapshot(before), .. (before.Undo ?? []).Take(Limit - 1)], Redo = [] };
    }

    internal static DeskCanvas Undo(DeskCanvas board)
    {
        if (board.Undo is not { Length: > 0 } undo)
            return board;
        return board with { Name = undo[0].Name, Items = undo[0].Items, Undo = undo[1..],
            Redo = [Snapshot(board), .. (board.Redo ?? []).Take(Limit - 1)] };
    }

    internal static DeskCanvas Redo(DeskCanvas board)
    {
        if (board.Redo is not { Length: > 0 } redo)
            return board;
        return board with { Name = redo[0].Name, Items = redo[0].Items, Redo = redo[1..],
            Undo = [Snapshot(board), .. (board.Undo ?? []).Take(Limit - 1)] };
    }

    internal static DeskCanvas Restore(DeskCanvas board, Guid revision)
    {
        var saved = (board.Undo ?? []).Concat(board.Redo ?? []).FirstOrDefault(item => item.Id == revision) ??
            throw new ArgumentException("This version is no longer available.");
        return Record(board, board with { Name = saved.Name, Items = saved.Items });
    }
}
