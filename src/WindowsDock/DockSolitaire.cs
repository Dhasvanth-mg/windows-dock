namespace WindowsDock;

internal sealed class SolitaireColumn
{
    public List<int> Cards { get; set; } = [];
    public int Hidden { get; set; }
    internal SolitaireColumn Copy() => new() { Cards = [.. Cards], Hidden = Hidden };
}
internal sealed class SolitaireState
{
    public List<int> Stock { get; set; } = [];
    public List<int> Waste { get; set; } = [];
    public List<int>[] Foundations { get; set; } = [[], [], [], []];
    public SolitaireColumn[] Columns { get; set; } = [];
    public int Draw { get; set; } = 1;
    public int Moves { get; set; }
    internal bool Won => Foundations.All(pile => pile.Count == 13);
    internal SolitaireState Copy() => new() { Stock = [.. Stock], Waste = [.. Waste], Foundations = Foundations.Select(pile => pile.ToList()).ToArray(), Columns = Columns.Select(column => column.Copy()).ToArray(), Draw = Draw, Moves = Moves };
}
internal readonly record struct SolitaireSpot(int Kind, int Pile = 0, int Card = -1);
internal sealed record SolitaireHint(SolitaireSpot From, SolitaireSpot To, string Text);
internal sealed record SolitaireSave(SolitaireState Current, SolitaireState[] History);

internal sealed class SolitaireGame
{
    internal SolitaireState State { get; private set; }
    internal readonly List<SolitaireState> History = [];
    internal SolitaireGame(int draw = 1, int? seed = null)
    {
        var cards = Enumerable.Range(0, 52).ToArray(); new Random(seed ?? Random.Shared.Next()).Shuffle(cards);
        State = new() { Draw = draw == 3 ? 3 : 1, Columns = new SolitaireColumn[7] }; var next = 0;
        // Deal one column at a time, leaving its top card exposed.
        for (var column = 0; column < 7; column++) { State.Columns[column] = new() { Cards = cards.Skip(next).Take(column + 1).ToList(), Hidden = column }; next += column + 1; }
        State.Stock = cards.Skip(next).ToList();
    }
    internal SolitaireGame(SolitaireSave saved)
    {
        if (!Valid(saved.Current)) throw new ArgumentException("Invalid solitaire deal.");
        State = saved.Current.Copy(); History.AddRange((saved.History ?? []).TakeLast(100).Where(Valid).Select(state => state.Copy()));
    }
    internal SolitaireSave Snapshot() => new(State.Copy(), History.Select(state => state.Copy()).ToArray());
    internal static bool Red(int card) => card / 13 is 1 or 3;
    internal static bool Valid(SolitaireState? state)
    {
        if (state is not { Draw: 1 or 3, Moves: >= 0 and <= 1_000_000, Stock: not null, Waste: not null, Foundations.Length: 4, Columns.Length: 7 } ||
            state.Foundations.Any(pile => pile == null) || state.Columns.Any(column => column?.Cards == null || column.Hidden < 0 || column.Hidden > column.Cards.Count || column.Cards.Count > 0 && column.Hidden == column.Cards.Count)) return false;
        var all = state.Stock.Concat(state.Waste).Concat(state.Foundations.SelectMany(pile => pile)).Concat(state.Columns.SelectMany(column => column.Cards)).ToArray();
        return all.Length == 52 && all.Order().SequenceEqual(Enumerable.Range(0, 52)) &&
            state.Foundations.Select((pile, suit) => pile.Select((card, rank) => card == suit * 13 + rank).All(value => value)).All(value => value) &&
            state.Columns.All(column => Run(column.Cards.Skip(column.Hidden).ToArray()));
    }
    private static bool Run(IReadOnlyList<int> cards) => Enumerable.Range(1, Math.Max(0, cards.Count - 1)).All(at => cards[at - 1] % 13 == cards[at] % 13 + 1 && Red(cards[at - 1]) != Red(cards[at]));
    private void Remember() { History.Add(State.Copy()); if (History.Count > 100) History.RemoveAt(0); }
    internal bool Undo() { if (History.Count == 0) return false; State = History[^1]; History.RemoveAt(History.Count - 1); return true; }
    internal bool Draw()
    {
        if (State.Won || State.Stock.Count == 0 && State.Waste.Count == 0) return false;
        Remember();
        if (State.Stock.Count == 0) { State.Stock = State.Waste.AsEnumerable().Reverse().ToList(); State.Waste.Clear(); }
        else for (var count = 0; count < State.Draw && State.Stock.Count > 0; count++) { State.Waste.Add(State.Stock[^1]); State.Stock.RemoveAt(State.Stock.Count - 1); }
        State.Moves++; return true;
    }
    internal int[] Cards(SolitaireSpot from)
    {
        if (from.Kind == 0 && from.Pile is >= 0 and < 7)
        {
            var column = State.Columns[from.Pile]; var at = from.Card < 0 ? column.Cards.Count - 1 : from.Card;
            return at >= column.Hidden && at < column.Cards.Count ? column.Cards.Skip(at).ToArray() : [];
        }
        if (from.Kind == 1) return State.Waste.TakeLast(1).ToArray();
        if (from.Kind == 2 && from.Pile is >= 0 and < 4) return State.Foundations[from.Pile].TakeLast(1).ToArray();
        return [];
    }
    internal bool CanMove(SolitaireSpot from, SolitaireSpot to)
    {
        if (State.Won || from.Kind == to.Kind && from.Pile == to.Pile) return false;
        var cards = Cards(from); if (cards.Length == 0 || !Run(cards)) return false;
        if (to.Kind == 2 && to.Pile is >= 0 and < 4) return cards.Length == 1 && cards[0] / 13 == to.Pile && cards[0] % 13 == State.Foundations[to.Pile].Count;
        if (to.Kind != 0 || to.Pile is < 0 or >= 7) return false;
        var column = State.Columns[to.Pile].Cards;
        return column.Count == 0 ? cards[0] % 13 == 12 : column[^1] % 13 == cards[0] % 13 + 1 && Red(column[^1]) != Red(cards[0]);
    }
    internal bool Move(SolitaireSpot from, SolitaireSpot to)
    {
        if (!CanMove(from, to)) return false;
        var cards = Cards(from); Remember();
        var source = from.Kind == 0 ? State.Columns[from.Pile].Cards : from.Kind == 1 ? State.Waste : State.Foundations[from.Pile];
        source.RemoveRange(source.Count - cards.Length, cards.Length);
        if (from.Kind == 0 && State.Columns[from.Pile].Hidden >= source.Count && source.Count > 0) State.Columns[from.Pile].Hidden = source.Count - 1;
        if (from.Kind == 0 && source.Count == 0) State.Columns[from.Pile].Hidden = 0;
        if (to.Kind == 2) State.Foundations[to.Pile].Add(cards[0]); else State.Columns[to.Pile].Cards.AddRange(cards);
        State.Moves++; return true;
    }
    internal bool ToFoundation(SolitaireSpot from)
    {
        var cards = Cards(from); return cards.Length == 1 && Move(from, new(2, cards[0] / 13));
    }
    internal IEnumerable<SolitaireSpot> Sources()
    {
        if (State.Waste.Count > 0) yield return new(1);
        for (var column = 0; column < 7; column++) for (var card = State.Columns[column].Cards.Count - 1; card >= State.Columns[column].Hidden; card--) yield return new(0, column, card);
    }
    internal SolitaireHint? Hint()
    {
        foreach (var from in Sources()) { var card = Cards(from); if (card.Length == 1 && CanMove(from, new(2, card[0] / 13))) return new(from, new(2, card[0] / 13), "Move the exposed card to its foundation."); }
        foreach (var from in Sources()) for (var to = 0; to < 7; to++)
            if (CanMove(from, new(0, to)) && !(from.Kind == 0 && from.Card == 0 && State.Columns[to].Cards.Count == 0)) return new(from, new(0, to), $"Move the selected card or stack to column {to + 1}.");
        return State.Stock.Count > 0 || State.Waste.Count > 0 ? new(new(3), new(1), State.Stock.Count > 0 ? "Draw from the stock." : "Recycle the waste into the stock.") : null;
    }
    internal bool CanFinish => !State.Won && State.Stock.Count == 0 && State.Waste.Count == 0 && State.Columns.All(column => column.Hidden == 0);
    internal bool Finish()
    {
        if (!CanFinish) return false;
        var before = State.Copy(); var history = History.TakeLast(99).ToArray();
        for (var step = 0; step < 52 && !State.Won; step++)
        {
            var from = Sources().FirstOrDefault(source => { var cards = Cards(source); return cards.Length == 1 && CanMove(source, new(2, cards[0] / 13)); }, new(-1));
            if (from.Kind == -1 || !ToFoundation(from)) break;
        }
        // One takeback restores the table before auto-finish.
        History.Clear(); History.AddRange(history); History.Add(before); return State.Won;
    }
}
