using System.Diagnostics;
using System.Text;
using System.Threading;

namespace WindowsDock;

internal readonly record struct ChessMove(int From, int To, int Promotion = 0)
{
    internal string Uci => ChessRules.Square(From) + ChessRules.Square(To) + (Promotion == 0 ? "" : " pnbrqk"[Promotion].ToString());
}
internal sealed class ChessPosition
{
    public int[] Board { get; set; } = new int[64];
    public bool White { get; set; } = true;
    public int Castling { get; set; } = 15;
    public int EnPassant { get; set; } = -1;
    public int Halfmove { get; set; }
    public int Fullmove { get; set; } = 1;
    public int LastFrom { get; set; } = -1;
    public int LastTo { get; set; } = -1;
    public string LastMove { get; set; } = "";
    internal ChessPosition Copy() => new() { Board = [.. Board], White = White, Castling = Castling, EnPassant = EnPassant, Halfmove = Halfmove, Fullmove = Fullmove, LastFrom = LastFrom, LastTo = LastTo, LastMove = LastMove };
}
internal sealed record ChessSave(ChessPosition Current, ChessPosition[] History, string? Result = null);

internal sealed class ChessGame
{
    internal ChessPosition Position { get; private set; }
    internal readonly List<ChessPosition> History = [];
    internal string? Result { get; private set; }
    internal bool CanClaimDraw => Result == null && (Position.Halfmove >= 100 || Repetitions() >= 3);
    internal ChessGame() => Position = ChessRules.FromFen("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
    internal ChessGame(ChessSave save)
    {
        if (!ChessRules.Valid(save.Current)) throw new ArgumentException("Invalid chess position.");
        Position = save.Current.Copy(); History.AddRange((save.History ?? []).TakeLast(256).Where(ChessRules.Valid).Select(state => state.Copy()));
        Result = save.Result is { Length: <= 120 } ? save.Result : null; Assess();
    }
    internal ChessSave Snapshot() => new(Position.Copy(), History.Select(state => state.Copy()).ToArray(), Result);
    internal bool Play(ChessMove move)
    {
        if (Result != null) return false;
        var legal = ChessRules.Legal(Position); if (!legal.Contains(move)) return false;
        var label = ChessRules.Notation(Position, move, legal); History.Add(Position.Copy()); if (History.Count > 256) History.RemoveAt(0);
        Position = ChessRules.Apply(Position, move); Position.LastMove = label; Assess();
        if (Result?.Contains("checkmate", StringComparison.OrdinalIgnoreCase) == true) Position.LastMove += "#";
        else if (ChessRules.InCheck(Position, Position.White)) Position.LastMove += "+";
        return true;
    }
    internal bool Undo() { if (History.Count == 0) return false; Position = History[^1]; History.RemoveAt(History.Count - 1); Result = null; Assess(); return true; }
    internal void Resign() { if (Result == null) Result = Position.White ? "Black wins by resignation." : "White wins by resignation."; }
    internal bool ClaimDraw()
    {
        if (!CanClaimDraw) return false;
        Result = Position.Halfmove >= 100 ? "Draw by the fifty-move rule." : "Draw by threefold repetition."; return true;
    }
    private int Repetitions()
    {
        if (History.Count < 8) return 1;
        var key = ChessRules.Key(Position); return 1 + History.Count(state => ChessRules.Key(state) == key);
    }
    private void Assess()
    {
        if (Result != null) return;
        var legal = ChessRules.Legal(Position);
        if (legal.Count == 0) Result = ChessRules.InCheck(Position, Position.White) ? (Position.White ? "Black" : "White") + " wins by checkmate." : "Draw by stalemate.";
        else if (ChessRules.Insufficient(Position)) Result = "Draw by insufficient material.";
        else if (Position.Halfmove >= 150) Result = "Draw by the seventy-five-move rule.";
        else if (Repetitions() >= 5) Result = "Draw by fivefold repetition.";
    }
}

internal static class ChessRules
{
    private static readonly (int X, int Y)[] Knights = [(1, 2), (2, 1), (-1, 2), (-2, 1), (1, -2), (2, -1), (-1, -2), (-2, -1)];
    private static readonly (int X, int Y)[] Directions = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)];
    internal static string Square(int at) => at is >= 0 and < 64 ? ((char)('a' + at % 8)).ToString() + (at / 8 + 1) : "-";
    internal static bool Valid(ChessPosition? state) => state is { Board.Length: 64, Castling: >= 0 and <= 15, EnPassant: >= -1 and < 64, Halfmove: >= 0 and <= 10000, Fullmove: >= 1 and <= 10000, LastFrom: >= -1 and < 64, LastTo: >= -1 and < 64, LastMove.Length: <= 80 } &&
        state.Board.All(piece => piece is >= -6 and <= 6) && state.Board.Count(piece => piece == 6) == 1 && state.Board.Count(piece => piece == -6) == 1 && state.Board.Count(piece => piece != 0) <= 32 &&
        Enumerable.Range(0, 64).All(at => Math.Abs(state.Board[at]) != 1 || at / 8 is > 0 and < 7) && (state.EnPassant == -1 || state.EnPassant / 8 == (state.White ? 5 : 2)) &&
        !InCheck(state, !state.White);
    internal static ChessPosition FromFen(string fen)
    {
        var parts = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (parts.Length < 4) throw new ArgumentException("Incomplete FEN.");
        var position = new ChessPosition { White = parts[1] == "w", Castling = 0 }; var row = 7; var file = 0;
        foreach (var symbol in parts[0])
        {
            if (symbol == '/') { if (file != 8 || --row < 0) throw new ArgumentException("Invalid FEN board."); file = 0; continue; }
            if (symbol is >= '1' and <= '8') { file += symbol - '0'; if (file > 8) throw new ArgumentException("Invalid FEN row."); continue; }
            var piece = " pnbrqk".IndexOf(char.ToLowerInvariant(symbol));
            if (piece <= 0 || file >= 8) throw new ArgumentException("Invalid FEN piece.");
            position.Board[row * 8 + file++] = char.IsUpper(symbol) ? piece : -piece;
        }
        if (row != 0 || file != 8) throw new ArgumentException("Invalid FEN board.");
        foreach (var symbol in parts[2]) position.Castling |= symbol switch { 'K' => 1, 'Q' => 2, 'k' => 4, 'q' => 8, '-' => 0, _ => throw new ArgumentException("Invalid castling rights.") };
        if (parts[3] != "-")
        {
            if (parts[3].Length != 2 || parts[3][0] is < 'a' or > 'h' || parts[3][1] is < '1' or > '8') throw new ArgumentException("Invalid en passant square.");
            position.EnPassant = (parts[3][1] - '1') * 8 + parts[3][0] - 'a';
        }
        position.Halfmove = parts.Length > 4 && int.TryParse(parts[4], out var half) ? half : 0; position.Fullmove = parts.Length > 5 && int.TryParse(parts[5], out var full) ? full : 1;
        if (parts[1] is not ("w" or "b") || !Valid(position)) throw new ArgumentException("Invalid FEN position."); return position;
    }
    internal static string Fen(ChessPosition state)
    {
        var text = new StringBuilder();
        for (var row = 7; row >= 0; row--)
        {
            var empty = 0;
            for (var file = 0; file < 8; file++)
            {
                var piece = state.Board[row * 8 + file]; if (piece == 0) { empty++; continue; }
                if (empty > 0) { text.Append(empty); empty = 0; }
                var symbol = " pnbrqk"[Math.Abs(piece)]; text.Append(piece > 0 ? char.ToUpperInvariant(symbol) : symbol);
            }
            if (empty > 0) text.Append(empty); if (row > 0) text.Append('/');
        }
        var rights = string.Concat(Enumerable.Range(0, 4).Where(bit => (state.Castling & 1 << bit) != 0).Select(bit => "KQkq"[bit]));
        return text + (state.White ? " w " : " b ") + (rights.Length == 0 ? "-" : rights) + " " + Square(state.EnPassant) + " " + state.Halfmove + " " + state.Fullmove;
    }
    internal static string Key(ChessPosition state)
    {
        var fen = Fen(state).Split(' '); var ep = state.EnPassant;
        if (ep >= 0 && !Legal(state).Any(move => move.To == ep && Math.Abs(state.Board[move.From]) == 1 && state.Board[ep] == 0 && move.From % 8 != ep % 8)) fen[3] = "-";
        return string.Join(' ', fen.Take(4));
    }
    internal static bool InCheck(ChessPosition state, bool white)
    {
        var king = Array.IndexOf(state.Board, white ? 6 : -6); return king < 0 || Attacked(state, king, !white);
    }
    internal static bool Attacked(ChessPosition state, int square, bool white)
    {
        var sign = white ? 1 : -1; var x = square % 8; var y = square / 8;
        foreach (var dx in new[] { -1, 1 }) if (x + dx is >= 0 and < 8 && y - sign is >= 0 and < 8 && state.Board[(y - sign) * 8 + x + dx] == sign) return true;
        foreach (var (dx, dy) in Knights) if (x + dx is >= 0 and < 8 && y + dy is >= 0 and < 8 && state.Board[(y + dy) * 8 + x + dx] == sign * 2) return true;
        for (var direction = 0; direction < 8; direction++)
        {
            var (dx, dy) = Directions[direction]; var nx = x + dx; var ny = y + dy; var distance = 1;
            while (nx is >= 0 and < 8 && ny is >= 0 and < 8)
            {
                var piece = state.Board[ny * 8 + nx];
                if (piece != 0) { if (Math.Sign(piece) == sign && (Math.Abs(piece) == 5 || Math.Abs(piece) == (direction < 4 ? 4 : 3) || Math.Abs(piece) == 6 && distance == 1)) return true; break; }
                nx += dx; ny += dy; distance++;
            }
        }
        return false;
    }
    internal static List<ChessMove> Legal(ChessPosition state)
    {
        var legal = new List<ChessMove>();
        foreach (var move in Pseudo(state)) if (!InCheck(Apply(state, move), state.White)) legal.Add(move);
        return legal;
    }
    private static IEnumerable<ChessMove> Pseudo(ChessPosition state)
    {
        var sign = state.White ? 1 : -1;
        for (var from = 0; from < 64; from++)
        {
            var piece = state.Board[from]; if (piece * sign <= 0) continue;
            var type = Math.Abs(piece); var x = from % 8; var y = from / 8;
            if (type == 1)
            {
                var to = from + sign * 8;
                if (to is >= 0 and < 64 && state.Board[to] == 0)
                {
                    foreach (var move in PawnMoves(from, to)) yield return move;
                    if (y == (state.White ? 1 : 6) && state.Board[from + sign * 16] == 0) yield return new(from, from + sign * 16);
                }
                foreach (var dx in new[] { -1, 1 })
                {
                    to = from + sign * 8 + dx; if (x + dx is < 0 or >= 8 || to is < 0 or >= 64) continue;
                    if (state.Board[to] * sign < 0 && Math.Abs(state.Board[to]) != 6 || to == state.EnPassant && state.Board[to] == 0 && state.Board[to - sign * 8] == -sign)
                        foreach (var move in PawnMoves(from, to)) yield return move;
                }
            }
            else if (type == 2 || type == 6)
            {
                foreach (var (dx, dy) in type == 2 ? Knights : Directions)
                    if (x + dx is >= 0 and < 8 && y + dy is >= 0 and < 8 && state.Board[(y + dy) * 8 + x + dx] * sign <= 0 && Math.Abs(state.Board[(y + dy) * 8 + x + dx]) != 6) yield return new(from, (y + dy) * 8 + x + dx);
                if (type == 6 && from == (state.White ? 4 : 60) && !InCheck(state, state.White))
                {
                    var rights = state.White ? 1 : 4;
                    if ((state.Castling & rights) != 0 && state.Board[from + 3] == sign * 4 && state.Board[from + 1] == 0 && state.Board[from + 2] == 0 && !Attacked(state, from + 1, !state.White) && !Attacked(state, from + 2, !state.White)) yield return new(from, from + 2);
                    if ((state.Castling & rights * 2) != 0 && state.Board[from - 4] == sign * 4 && state.Board[from - 1] == 0 && state.Board[from - 2] == 0 && state.Board[from - 3] == 0 && !Attacked(state, from - 1, !state.White) && !Attacked(state, from - 2, !state.White)) yield return new(from, from - 2);
                }
            }
            else for (var direction = 0; direction < 8; direction++)
            {
                if (type == 3 && direction < 4 || type == 4 && direction >= 4) continue;
                var (dx, dy) = Directions[direction]; var nx = x + dx; var ny = y + dy;
                while (nx is >= 0 and < 8 && ny is >= 0 and < 8)
                {
                    var to = ny * 8 + nx; if (state.Board[to] * sign > 0 || Math.Abs(state.Board[to]) == 6) break;
                    yield return new(from, to); if (state.Board[to] != 0) break; nx += dx; ny += dy;
                }
            }
        }
    }
    private static IEnumerable<ChessMove> PawnMoves(int from, int to)
    { if (to / 8 is 0 or 7) foreach (var promotion in new[] { 5, 4, 3, 2 }) yield return new(from, to, promotion); else yield return new(from, to); }
    internal static ChessPosition Apply(ChessPosition state, ChessMove move)
    {
        var result = state.Copy(); var piece = result.Board[move.From]; var capture = result.Board[move.To]; var sign = Math.Sign(piece);
        result.Board[move.From] = 0; result.Board[move.To] = move.Promotion == 0 ? piece : sign * move.Promotion;
        if (Math.Abs(piece) == 1 && move.To == state.EnPassant && capture == 0 && move.From % 8 != move.To % 8) result.Board[move.To - sign * 8] = 0;
        if (Math.Abs(piece) == 6)
        {
            result.Castling &= sign > 0 ? 12 : 3;
            if (Math.Abs(move.To - move.From) == 2)
            {
                var rookFrom = move.To > move.From ? move.From + 3 : move.From - 4; var rookTo = move.To > move.From ? move.From + 1 : move.From - 1;
                result.Board[rookTo] = result.Board[rookFrom]; result.Board[rookFrom] = 0;
            }
        }
        foreach (var square in new[] { move.From, move.To }) result.Castling &= square switch { 0 => 13, 7 => 14, 56 => 7, 63 => 11, _ => 15 };
        result.EnPassant = Math.Abs(piece) == 1 && Math.Abs(move.To - move.From) == 16 ? (move.From + move.To) / 2 : -1;
        result.Halfmove = Math.Abs(piece) == 1 || capture != 0 ? 0 : state.Halfmove + 1; result.Fullmove = state.Fullmove + (state.White ? 0 : 1); result.White = !state.White;
        result.LastFrom = move.From; result.LastTo = move.To; return result;
    }
    internal static bool Insufficient(ChessPosition state)
    {
        var pieces = Enumerable.Range(0, 64).Where(at => state.Board[at] != 0 && Math.Abs(state.Board[at]) != 6).ToArray();
        if (pieces.Length == 0) return true;
        if (pieces.Length == 1) return Math.Abs(state.Board[pieces[0]]) is 2 or 3;
        return pieces.All(at => Math.Abs(state.Board[at]) == 3) && pieces.Select(at => (at % 8 + at / 8) % 2).Distinct().Count() == 1;
    }
    internal static string Notation(ChessPosition state, ChessMove move, List<ChessMove> legal)
    {
        var piece = Math.Abs(state.Board[move.From]); if (piece == 6 && Math.Abs(move.To - move.From) == 2) return move.To > move.From ? "O-O" : "O-O-O";
        var capture = state.Board[move.To] != 0 || piece == 1 && move.From % 8 != move.To % 8;
        var prefix = piece == 1 ? capture ? ((char)('a' + move.From % 8)).ToString() : "" : " PNBRQK"[piece].ToString();
        if (piece != 1)
        {
            var others = legal.Where(other => other.To == move.To && other.From != move.From && state.Board[other.From] == state.Board[move.From]).ToArray();
            if (others.Length > 0) prefix += others.All(other => other.From % 8 != move.From % 8) ? ((char)('a' + move.From % 8)).ToString() : others.All(other => other.From / 8 != move.From / 8) ? (move.From / 8 + 1).ToString() : Square(move.From);
        }
        return prefix + (capture ? "x" : "") + Square(move.To) + (move.Promotion == 0 ? "" : "=" + " PNBRQK"[move.Promotion]);
    }
    internal static ChessMove? Computer(ChessPosition position, int difficulty, CancellationToken token)
    {
        var clock = Stopwatch.StartNew(); var budget = difficulty switch { 0 => 100, 2 => 650, _ => 280 }; var maxDepth = difficulty switch { 0 => 1, 2 => 4, _ => 3 };
        var moves = Legal(position); if (moves.Count == 0) return null;
        var best = moves[0]; var nodes = 0;
        try
        {
            for (var depth = 1; depth <= maxDepth; depth++)
            {
                var candidate = best; var score = -100000;
                foreach (var move in moves.OrderByDescending(move => move == best ? 10000 : Priority(position, move)))
                {
                    var value = -Search(Apply(position, move), depth - 1, -100000, -score, 1);
                    if (value > score) { score = value; candidate = move; }
                }
                best = candidate;
            }
        }
        catch (TimeoutException) { }
        return best;
        int Search(ChessPosition state, int depth, int alpha, int beta, int ply)
        {
            token.ThrowIfCancellationRequested(); if ((++nodes & 31) == 0 && clock.ElapsedMilliseconds >= budget) throw new TimeoutException();
            var legal = Legal(state); if (legal.Count == 0) return InCheck(state, state.White) ? -90000 + ply : 0;
            if (Insufficient(state) || state.Halfmove >= 100) return 0;
            if (depth <= 0) return Evaluate(state) * (state.White ? 1 : -1);
            foreach (var move in legal.OrderByDescending(move => Priority(state, move)))
            { var value = -Search(Apply(state, move), depth - 1, -beta, -alpha, ply + 1); if (value >= beta) return value; alpha = Math.Max(alpha, value); }
            return alpha;
        }
    }
    private static readonly int[] Values = [0, 100, 320, 335, 500, 900, 20000];
    private static int Priority(ChessPosition state, ChessMove move) => Values[Math.Abs(state.Board[move.To])] * 10 - Values[Math.Abs(state.Board[move.From])] + move.Promotion * 100;
    private static int Evaluate(ChessPosition state)
    {
        var total = 0;
        for (var at = 0; at < 64; at++)
        {
            var piece = state.Board[at]; if (piece == 0) continue; var type = Math.Abs(piece); var row = piece > 0 ? at / 8 : 7 - at / 8;
            var center = 7 - Math.Abs(at % 8 * 2 - 7) - Math.Abs(at / 8 * 2 - 7);
            total += Math.Sign(piece) * (Values[type] + (type == 1 ? row * 9 : type is 2 or 3 ? center * 5 : type == 6 && state.Fullmove < 20 ? -center * 3 : 0));
        }
        return total;
    }
}
