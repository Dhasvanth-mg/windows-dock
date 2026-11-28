using System.Diagnostics;
using System.Threading;

namespace WindowsDock;

internal sealed class ReversiState
{
    public int[] Board { get; set; } = new int[64];
    public int Player { get; set; } = 1;
    public int Last { get; set; } = -1;
    public string Message { get; set; } = "Black moves first.";
    internal ReversiState Copy() => new() { Board = [.. Board], Player = Player, Last = Last, Message = Message };
}
internal sealed record ReversiSave(ReversiState Current, ReversiState[] History);
internal sealed class ReversiGame
{
    internal ReversiState State { get; private set; }
    internal readonly List<ReversiState> History = [];
    private static readonly (int X, int Y)[] Directions = [(-1, -1), (0, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (0, 1), (1, 1)];
    internal ReversiGame() { State = new(); State.Board[27] = State.Board[36] = -1; State.Board[28] = State.Board[35] = 1; }
    internal ReversiGame(ReversiSave save) { if (!Valid(save.Current)) throw new ArgumentException("Invalid Reversi board."); State = save.Current.Copy(); History.AddRange((save.History ?? []).TakeLast(60).Where(Valid).Select(state => state.Copy())); }
    internal static bool Valid(ReversiState? state) => state is { Board.Length: 64, Player: 1 or -1, Last: >= -1 and < 64, Message.Length: <= 300 } && state.Board.All(piece => piece is -1 or 0 or 1) && state.Board.Count(piece => piece != 0) >= 4;
    internal ReversiSave Snapshot() => new(State.Copy(), History.Select(state => state.Copy()).ToArray());
    internal static int[] Flips(ReversiState state, int at, int player)
    {
        if (at < 0 || at >= 64 || state.Board[at] != 0) return [];
        var result = new List<int>();
        foreach (var (dx, dy) in Directions)
        {
            var line = new List<int>(); var x = at % 8 + dx; var y = at / 8 + dy;
            while (x is >= 0 and < 8 && y is >= 0 and < 8 && state.Board[y * 8 + x] == -player) { line.Add(y * 8 + x); x += dx; y += dy; }
            if (line.Count > 0 && x is >= 0 and < 8 && y is >= 0 and < 8 && state.Board[y * 8 + x] == player) result.AddRange(line);
        }
        return result.ToArray();
    }
    internal static int[] Legal(ReversiState state, int player) => Enumerable.Range(0, 64).Where(at => Flips(state, at, player).Length > 0).ToArray();
    internal bool Ended => Legal(State, 1).Length == 0 && Legal(State, -1).Length == 0;
    internal int Winner => Math.Sign(State.Board.Sum());
    internal bool Play(int at)
    {
        if (Ended) return false;
        var flips = Flips(State, at, State.Player); if (flips.Length == 0) return false;
        History.Add(State.Copy()); Apply(State, at, flips); return true;
    }
    private static void Apply(ReversiState state, int at, int[] flips)
    {
        state.Board[at] = state.Player; foreach (var square in flips) state.Board[square] = state.Player;
        state.Last = at; state.Player = -state.Player;
        if (Legal(state, state.Player).Length == 0)
        {
            state.Player = -state.Player;
            state.Message = Legal(state, state.Player).Length == 0 ? "Game over." : (state.Player == 1 ? "White" : "Black") + " passes. " + (state.Player == 1 ? "Black" : "White") + " plays again.";
        }
        else state.Message = (state.Player == 1 ? "Black" : "White") + " to move.";
    }
    internal bool Undo() { if (History.Count == 0) return false; State = History[^1]; History.RemoveAt(History.Count - 1); return true; }
    internal static int Computer(ReversiState position, int difficulty, CancellationToken token)
    {
        var clock = Stopwatch.StartNew(); var budget = difficulty switch { 0 => 80, 2 => 450, _ => 200 }; var maxDepth = difficulty switch { 0 => 1, 2 => 5, _ => 3 };
        var legal = Legal(position, position.Player); if (legal.Length == 0) return -1;
        var best = legal[0];
        for (var depth = 1; depth <= maxDepth; depth++)
        {
            var candidate = best; var score = int.MinValue; var complete = true;
            foreach (var move in legal.OrderByDescending(Weight))
            {
                if (clock.ElapsedMilliseconds >= budget) { complete = false; break; }
                token.ThrowIfCancellationRequested(); var next = position.Copy(); Apply(next, move, Flips(next, move, next.Player));
                var value = Search(next, depth - 1, position.Player, -100000, 100000);
                if (value > score) { score = value; candidate = move; }
            }
            if (complete || depth == 1) best = candidate; else break;
        }
        return best;

        int Search(ReversiState state, int depth, int player, int alpha, int beta)
        {
            token.ThrowIfCancellationRequested();
            var moves = Legal(state, state.Player);
            if (moves.Length == 0) return state.Board.Sum() * player * 1000;
            if (depth == 0 || clock.ElapsedMilliseconds >= budget) return Evaluate(state, player);
            var maximize = state.Player == player; var score = maximize ? -100000 : 100000;
            foreach (var at in moves.OrderByDescending(Weight))
            {
                var next = state.Copy(); Apply(next, at, Flips(next, at, next.Player)); var value = Search(next, depth - 1, player, alpha, beta);
                if (maximize) { score = Math.Max(score, value); alpha = Math.Max(alpha, score); } else { score = Math.Min(score, value); beta = Math.Min(beta, score); }
                if (beta <= alpha || clock.ElapsedMilliseconds >= budget) break;
            }
            return score;
        }
    }
    private static int Weight(int at) => at is 0 or 7 or 56 or 63 ? 120 : at is 9 or 14 or 49 or 54 ? -45 : at % 8 is 0 or 7 || at / 8 is 0 or 7 ? 15 : 2;
    private static int Evaluate(ReversiState state, int player) => Enumerable.Range(0, 64).Sum(at => Weight(at) * state.Board[at] * player) + (Legal(state, player).Length - Legal(state, -player).Length) * 7;
}
