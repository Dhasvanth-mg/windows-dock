using System.Text.Json;
using Xunit;

namespace WindowsDock.Tests;

public sealed class MinesGameTests
{
    [Theory]
    [InlineData(0, 10)] [InlineData(1, 40)] [InlineData(2, 99)]
    public void FirstRevealAndItsNeighboursAreSafeWithTheExactMineCount(int difficulty, int mines)
    {
        var game = new MinesGame(difficulty, 25); var at = game.State.Columns + 2;
        Assert.True(game.Reveal(at)); Assert.False(game.State.Lost); Assert.Equal(mines, game.State.Mines.Count(mine => mine));
        Assert.All(game.Neighbours(at).Append(at), square => Assert.False(game.State.Mines[square]));
        Assert.True(MinesGame.Valid(game.State));
    }
    [Fact]
    public void FlagsPreventAccidentalRevealsAndFloodAndWinSurviveSerialization()
    {
        var game = new MinesGame(0, 20); game.Flag(4); Assert.False(game.Reveal(4)); Assert.False(game.State.Started); game.Flag(4); game.Reveal(4);
        Assert.True(game.State.Open.Count(open => open) > 1);
        var restored = new MinesGame(JsonSerializer.Deserialize<MinesState>(JsonSerializer.Serialize(game.State))!);
        for (var at = 0; at < restored.State.Open.Length; at++) if (!restored.State.Mines[at]) restored.Reveal(at);
        Assert.True(restored.State.Won); Assert.False(restored.Flag(0)); Assert.True(MinesGame.Valid(restored.State));
    }
    [Fact]
    public void AFlaggedChordRevealsNeighboursButIncorrectFlagsCanExplodeAMine()
    {
        var game = new MinesGame(0, 17); game.Reveal(40);
        var number = Enumerable.Range(0, 81).First(at => game.State.Open[at] && game.Adjacent(at) > 0 && game.Neighbours(at).Any(n => !game.State.Open[n] && !game.State.Mines[n]));
        foreach (var at in game.Neighbours(number).Where(at => game.State.Mines[at])) game.Flag(at);
        Assert.True(game.Chord(number)); Assert.False(game.State.Lost);
        var mine = Array.FindIndex(game.State.Mines, value => value); if (game.State.Flags[mine]) game.Flag(mine);
        game.Reveal(mine); Assert.True(game.State.Lost); Assert.Equal(mine, game.State.Exploded); Assert.False(game.Reveal(0));
    }
}

public sealed class SolitaireGameTests
{
    [Fact]
    public void DealsAllCardsOnceAndDrawThreeRecyclesInTheOriginalOrder()
    {
        var game = new SolitaireGame(3, 12); Assert.True(SolitaireGame.Valid(game.State));
        Assert.Equal(24, game.State.Stock.Count); Assert.Equal(Enumerable.Range(0, 7), game.State.Columns.Select(column => column.Hidden));
        var original = game.State.Stock.ToArray(); for (var draw = 0; draw < 8; draw++) Assert.True(game.Draw());
        Assert.Empty(game.State.Stock); Assert.Equal(24, game.State.Waste.Count); game.Draw(); Assert.Equal(original, game.State.Stock);
        Assert.True(game.Undo()); Assert.Empty(game.State.Stock); Assert.Equal(24, game.State.Waste.Count);
    }
    [Fact]
    public void TableauRequiresAlternatingDescendingCardsAndOnlyKingsEnterEmptyColumns()
    {
        var game = Arranged(); game.State.Columns[0].Cards = [6]; game.State.Columns[1].Cards = [18]; game.State.Columns[2].Cards = [5];
        Assert.True(game.Move(new(0, 1), new(0, 0))); Assert.Equal(new[] { 6, 18 }, game.State.Columns[0].Cards);
        Assert.False(game.Move(new(0, 2), new(0, 0))); Assert.False(game.Move(new(0, 2), new(0, 3)));
        game.State.Columns[2].Cards = [12]; Assert.True(game.Move(new(0, 2), new(0, 3)));
    }
    [Fact]
    public void FoundationsFollowTheirSuitAndMovingATopCardRevealsTheNextOne()
    {
        var game = Arranged(); game.State.Columns[0].Cards = [10, 0]; game.State.Columns[0].Hidden = 1;
        Assert.False(game.Move(new(0, 0, 0), new(0, 1))); Assert.False(game.Move(new(0, 0), new(2, 1)));
        Assert.True(game.ToFoundation(new(0, 0))); Assert.Equal(0, game.State.Columns[0].Hidden); Assert.Equal(new[] { 0 }, game.State.Foundations[0]);
        Assert.True(game.Undo()); Assert.Equal(1, game.State.Columns[0].Hidden); Assert.Empty(game.State.Foundations[0]);
    }
    [Fact]
    public void AutoFinishAndUndoPreserveTheEntireDealAndSaveHistory()
    {
        var game = Arranged(); game.State.Stock.Clear();
        for (var suit = 0; suit < 4; suit++) game.State.Columns[suit].Cards = Enumerable.Range(0, 13).Reverse().Select(rank => (suit + rank) % 4 * 13 + rank).ToList();
        Assert.True(SolitaireGame.Valid(game.State)); Assert.True(game.CanFinish); Assert.True(game.Finish()); Assert.True(game.State.Won);
        Assert.True(game.Undo()); Assert.False(game.State.Won); Assert.True(SolitaireGame.Valid(game.State));
        var restored = new SolitaireGame(JsonSerializer.Deserialize<SolitaireSave>(JsonSerializer.Serialize(game.Snapshot()))!);
        Assert.True(SolitaireGame.Valid(restored.State)); Assert.NotNull(restored.Hint());
    }
    private static SolitaireGame Arranged()
    {
        var game = new SolitaireGame(1, 2); game.State.Stock.Clear(); game.State.Waste.Clear();
        foreach (var column in game.State.Columns) { column.Cards.Clear(); column.Hidden = 0; }
        return game;
    }
}

public sealed class ChessGameTests
{
    [Theory]
    [InlineData(1, 20)] [InlineData(2, 400)] [InlineData(3, 8902)]
    public void OpeningMoveTreeMatchesTheReferenceCounts(int depth, long expected) => Assert.Equal(expected, Perft(new ChessGame().Position, depth));
    [Theory]
    [InlineData(1, 48)] [InlineData(2, 2039)] [InlineData(3, 97862)]
    public void CastlingAndPinnedPositionMatchesReferenceMoveCounts(int depth, long expected)
    {
        var position = ChessRules.FromFen("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1"); Assert.Equal(expected, Perft(position, depth));
    }
    [Fact]
    public void CastlingMovesTheRookAndCannotCrossAnAttackedSquare()
    {
        var position = ChessRules.FromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
        var move = ChessRules.Legal(position).Single(move => move.Uci == "e1g1"); var result = ChessRules.Apply(position, move);
        Assert.Equal(6, result.Board[6]); Assert.Equal(4, result.Board[5]); Assert.Equal(0, result.Board[7]); Assert.Equal(12, result.Castling);
        var attacked = ChessRules.FromFen("r3kr1r/8/8/8/8/8/8/R3K2R w KQ - 0 1"); Assert.DoesNotContain(ChessRules.Legal(attacked), move => move.Uci == "e1g1");
    }
    [Fact]
    public void EnPassantIsImmediateAndCannotExposeItsOwnKing()
    {
        var position = ChessRules.FromFen("k7/8/8/3pP3/8/8/8/4K3 w - d6 0 1");
        var move = ChessRules.Legal(position).Single(move => move.Uci == "e5d6"); var result = ChessRules.Apply(position, move);
        Assert.Equal(0, result.Board[35]); Assert.Equal(1, result.Board[43]); Assert.Equal(-1, result.EnPassant);
        var pinned = ChessRules.FromFen("k3r3/8/8/3pP3/8/8/8/4K3 w - d6 0 1"); Assert.DoesNotContain(ChessRules.Legal(pinned), move => move.Uci == "e5d6");
        Assert.DoesNotContain(ChessRules.Legal(ChessRules.Apply(position, new(4, 5))), move => move.Uci == "d5e4");
    }
    [Fact]
    public void PromotionOffersAllFourPiecesAndCheckmateIsDetected()
    {
        var position = ChessRules.FromFen("7k/P7/8/8/8/8/8/7K w - - 0 1");
        Assert.Equal(new[] { 2, 3, 4, 5 }, ChessRules.Legal(position).Where(move => move.From == 48).Select(move => move.Promotion).Order());
        var game = new ChessGame(); foreach (var uci in new[] { "f2f3", "e7e5", "g2g4", "d8h4" }) Play(game, uci);
        Assert.Equal("Black wins by checkmate.", game.Result); Assert.EndsWith("#", game.Position.LastMove); Assert.True(game.Undo()); Assert.Null(game.Result);
    }
    [Fact]
    public void RepetitionStalemateMaterialAndFiftyMovesEndTheGame()
    {
        var game = new ChessGame(); for (var loop = 0; loop < 2; loop++) foreach (var uci in new[] { "g1f3", "g8f6", "f3g1", "f6g8" }) Play(game, uci);
        Assert.Null(game.Result); Assert.True(game.CanClaimDraw); Assert.True(game.ClaimDraw()); Assert.Equal("Draw by threefold repetition.", game.Result);
        var stalemate = new ChessGame(new(ChessRules.FromFen("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1"), [])); Assert.Contains("stalemate", stalemate.Result!);
        Assert.True(ChessRules.Insufficient(ChessRules.FromFen("7k/8/8/8/8/8/8/KN6 w - - 0 1")));
        var fifty = new ChessGame(new(ChessRules.FromFen("r3k3/8/8/8/8/8/8/R3K3 w - - 99 50"), [])); Play(fifty, "a1b1"); Assert.Null(fifty.Result); Assert.True(fifty.ClaimDraw()); Assert.Contains("fifty", fifty.Result!);
        var automatic = new ChessGame(new(ChessRules.FromFen("r3k3/8/8/8/8/8/8/R3K3 w - - 149 75"), [])); Play(automatic, "a1b1"); Assert.Contains("seventy-five", automatic.Result!);
        var fivefold = new ChessGame(); for (var loop = 0; loop < 4; loop++) foreach (var uci in new[] { "g1f3", "g8f6", "f3g1", "f6g8" }) Play(fivefold, uci); Assert.Contains("fivefold", fivefold.Result!);
    }
    [Fact]
    public void ComputerFindsMateAndCancellationAndSaveRoundTripsAreSafe()
    {
        var position = ChessRules.FromFen("7k/5Q2/6K1/8/8/8/8/8 w - - 0 1");
        var best = ChessRules.Computer(position, 1, CancellationToken.None); Assert.NotNull(best);
        var result = ChessRules.Apply(position, best!.Value); Assert.Empty(ChessRules.Legal(result)); Assert.True(ChessRules.InCheck(result, false));
        using var canceled = new CancellationTokenSource(); canceled.Cancel(); Assert.Throws<OperationCanceledException>(() => ChessRules.Computer(new ChessGame().Position, 2, canceled.Token));
        var game = new ChessGame(); Play(game, "e2e4"); var restored = new ChessGame(JsonSerializer.Deserialize<ChessSave>(JsonSerializer.Serialize(game.Snapshot()))!);
        Assert.Equal(ChessRules.Fen(game.Position), ChessRules.Fen(restored.Position)); Assert.True(restored.Undo()); Assert.Equal(20, ChessRules.Legal(restored.Position).Count);
    }
    private static void Play(ChessGame game, string uci) => Assert.True(game.Play(ChessRules.Legal(game.Position).Single(move => move.Uci == uci)));
    private static long Perft(ChessPosition position, int depth) => depth == 0 ? 1 : ChessRules.Legal(position).Sum(move => Perft(ChessRules.Apply(position, move), depth - 1));
}

public sealed class ReversiGameTests
{
    [Fact]
    public void APlayerWithoutAMovePassesAndTheOtherCanFinishTheBoard()
    {
        var state = new ReversiState { Board = Enumerable.Repeat(1, 64).ToArray() }; state.Board[0] = state.Board[7] = 0; state.Board[1] = state.Board[6] = -1;
        var game = new ReversiGame(new(state, [])); Assert.True(game.Play(0)); Assert.Equal(1, game.State.Player); Assert.Contains("White passes", game.State.Message); Assert.False(game.Ended);
        Assert.True(game.Play(7)); Assert.True(game.Ended); Assert.Equal(1, game.Winner);
    }

    [Fact]
    public void OpeningMovesFlipOnlyBracketsAndUndoRestoresTheBoard()
    {
        var game = new ReversiGame(); Assert.Equal(new[] { 19, 26, 37, 44 }, ReversiGame.Legal(game.State, 1));
        Assert.False(game.Play(0)); Assert.True(game.Play(19)); Assert.Equal(1, game.State.Board[27]); Assert.Equal(-1, game.State.Player); Assert.Equal(5, game.State.Board.Count(value => value != 0));
        Assert.True(game.Undo()); Assert.Equal(-1, game.State.Board[27]); Assert.Equal(1, game.State.Player);
    }
    [Fact]
    public void CompleteGamesPassAutomaticallyAndFinishWithoutBackgroundServices()
    {
        var game = new ReversiGame(); var random = new Random(19);
        for (var move = 0; move < 60 && !game.Ended; move++) { var legal = ReversiGame.Legal(game.State, game.State.Player); Assert.NotEmpty(legal); Assert.True(game.Play(legal[random.Next(legal.Length)])); }
        Assert.True(game.Ended); Assert.InRange(game.Winner, -1, 1);
        var restored = new ReversiGame(JsonSerializer.Deserialize<ReversiSave>(JsonSerializer.Serialize(game.Snapshot()))!); Assert.Equal(game.State.Board, restored.State.Board); Assert.True(restored.Ended);
    }
    [Fact]
    public void ComputerChoosesALegalMoveAndHonoursCancellation()
    {
        var game = new ReversiGame(); var move = ReversiGame.Computer(game.State, 1, CancellationToken.None); Assert.Contains(move, ReversiGame.Legal(game.State, 1));
        using var source = new CancellationTokenSource(); source.Cancel(); Assert.Throws<OperationCanceledException>(() => ReversiGame.Computer(game.State, 2, source.Token));
    }
}
