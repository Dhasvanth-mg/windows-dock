namespace WindowsDock;

internal sealed class MinesState
{
    public int Columns { get; set; } = 9;
    public int Rows { get; set; } = 9;
    public int MineCount { get; set; } = 10;
    public bool[] Mines { get; set; } = [];
    public bool[] Open { get; set; } = [];
    public bool[] Flags { get; set; } = [];
    public bool Started { get; set; }
    public bool Lost { get; set; }
    public bool Won { get; set; }
    public int Exploded { get; set; } = -1;
    public int Seconds { get; set; }
    public int Seed { get; set; }
    internal MinesState Copy() => new() { Columns = Columns, Rows = Rows, MineCount = MineCount, Mines = [.. Mines], Open = [.. Open], Flags = [.. Flags], Started = Started, Lost = Lost, Won = Won, Exploded = Exploded, Seconds = Seconds, Seed = Seed };
}

internal sealed class MinesGame
{
    internal MinesState State { get; }
    internal bool Ended => State.Lost || State.Won;
    internal MinesGame(int difficulty = 0, int? seed = null)
    {
        var (columns, rows, mines) = difficulty switch { 1 => (16, 16, 40), 2 => (30, 16, 99), _ => (9, 9, 10) };
        State = new() { Columns = columns, Rows = rows, MineCount = mines, Mines = new bool[columns * rows], Open = new bool[columns * rows], Flags = new bool[columns * rows], Seed = seed ?? Random.Shared.Next() };
    }
    internal MinesGame(MinesState saved) { if (!Valid(saved)) throw new ArgumentException("Invalid minefield."); State = saved.Copy(); }
    internal static bool Valid(MinesState? state) => state is { Seconds: >= 0 and <= 604800 } &&
        (state.Columns, state.Rows, state.MineCount) is (9, 9, 10) or (16, 16, 40) or (30, 16, 99) &&
        state.Mines?.Length == state.Columns * state.Rows && state.Open?.Length == state.Mines.Length && state.Flags?.Length == state.Mines.Length &&
        state.Mines.Count(value => value) == (state.Started ? state.MineCount : 0) && !(state.Lost && state.Won) &&
        state.Exploded >= -1 && state.Exploded < state.Mines.Length && (!state.Lost || state.Exploded >= 0 && state.Mines[state.Exploded]) &&
        (!state.Won || state.Open.Where((open, index) => open && !state.Mines[index]).Count() == state.Mines.Length - state.MineCount);
    internal IEnumerable<int> Neighbours(int index)
    {
        var x = index % State.Columns; var y = index / State.Columns;
        for (var dy = -1; dy <= 1; dy++) for (var dx = -1; dx <= 1; dx++)
            if ((dx != 0 || dy != 0) && x + dx >= 0 && x + dx < State.Columns && y + dy >= 0 && y + dy < State.Rows) yield return (y + dy) * State.Columns + x + dx;
    }
    internal int Adjacent(int index) => Neighbours(index).Count(at => State.Mines[at]);
    internal bool Flag(int index)
    {
        if (Ended || index < 0 || index >= State.Open.Length || State.Open[index]) return false;
        State.Flags[index] = !State.Flags[index]; return true;
    }
    internal bool Reveal(int index)
    {
        if (Ended || index < 0 || index >= State.Open.Length || State.Flags[index]) return false;
        if (State.Open[index]) return Chord(index);
        if (!State.Started)
        {
            var safe = Neighbours(index).Append(index).ToHashSet(); var random = new Random(State.Seed);
            var available = Enumerable.Range(0, State.Mines.Length).Where(at => !safe.Contains(at)).ToArray();
            random.Shuffle(available);
            foreach (var at in available.Take(State.MineCount)) State.Mines[at] = true;
            State.Started = true;
        }
        Open(index); CheckWin(); return true;
    }
    internal bool Chord(int index)
    {
        if (Ended || index < 0 || index >= State.Open.Length || !State.Open[index] || Adjacent(index) != Neighbours(index).Count(at => State.Flags[at])) return false;
        var changed = false;
        foreach (var at in Neighbours(index))
        {
            if (State.Open[at] || State.Flags[at]) continue;
            Open(at); changed = true; if (State.Lost) break;
        }
        CheckWin(); return changed;
    }
    private void Open(int index)
    {
        if (State.Mines[index]) { State.Open[index] = true; State.Lost = true; State.Exploded = index; return; }
        var queue = new Queue<int>(); queue.Enqueue(index);
        while (queue.Count > 0)
        {
            var at = queue.Dequeue(); if (State.Open[at] || State.Flags[at]) continue;
            State.Open[at] = true;
            if (Adjacent(at) == 0) foreach (var neighbour in Neighbours(at)) if (!State.Open[neighbour] && !State.Mines[neighbour]) queue.Enqueue(neighbour);
        }
    }
    private void CheckWin()
    {
        State.Won = !State.Lost && State.Open.Where((open, at) => open && !State.Mines[at]).Count() == State.Mines.Length - State.MineCount;
        if (State.Won) for (var at = 0; at < State.Mines.Length; at++) if (State.Mines[at]) State.Flags[at] = true;
    }
}
