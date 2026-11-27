using System.IO;
using Xunit;

namespace WindowsDock.Tests;

[Collection("DockData")]
public sealed class CasinoPresentationTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "casino-presentation-" + Guid.NewGuid().ToString("N"));
    public CasinoPresentationTests() => DockData.RootOverride = root;
    public void Dispose() { DockData.RootOverride = null; if (Directory.Exists(root)) Directory.Delete(root, true); }
    private static CasinoWallet Result(CasinoGame game, string detail) => new(1000, 1000, null,
        [new(game, 10, 20, 1000, detail, DateTimeOffset.UtcNow)]);

    [Fact]
    public void LegacyOpenHoldemShowsOnlyThePublicBoardAndNoOpponentCards()
    {
        var round = new CasinoRound(CasinoGame.Holdem, 10, [0, 12], [26, 27], [1, 2, 3, 4, 5], Point: 3);
        DockCasino.Update(_ => new(990, 1000, null, [], round));
        var frame = CasinoFrame.Wallet(DockCasino.Load(), CasinoGame.Holdem);
        Assert.Equal(new[] { 0, 12 }, frame.Player);
        Assert.Equal(new[] { 1, 2, 3 }, frame.Board);
        Assert.All(frame.Dealer, card => Assert.Null(card));
    }
    [Fact]
    public void BlackjackOnlyExposesTheDealersFirstCardWhileLive()
    {
        var wallet = new CasinoWallet(990, 1000, null, [], new(CasinoGame.Blackjack, 10, [0, 1], [12, 3], [4, 5]));
        var frame = CasinoFrame.Wallet(wallet, CasinoGame.Blackjack);
        Assert.Equal(new int?[] { 12, null }, frame.Dealer);
        var result = CasinoFrame.Wallet(Result(CasinoGame.Blackjack, "Won · You A♠ 2♠ (13) · Dealer K♠ 4♠ (14)"), CasinoGame.Blackjack);
        Assert.Equal(new[] { 0, 1 }, result.Player);
        Assert.Equal(new int?[] { 12, 3 }, result.Dealer);
    }
    [Theory]
    [InlineData((int)CasinoGame.EuropeanRoulette, "0 · Green · Red", 0)]
    [InlineData((int)CasinoGame.AmericanRoulette, "00 · Green · Number", 37)]
    [InlineData((int)CasinoGame.EuropeanRoulette, "32 · Red · Even", 32)]
    public void RouletteAnimationStopsOnTheRecordedPocket(int value, string detail, int pocket)
    {
        var game = (CasinoGame)value;
        Assert.Equal(pocket, CasinoFrame.Wallet(Result(game, detail), game).Wheel);
    }
    [Fact]
    public void DiceFramesUseTheActualDiceInsteadOfCardsOrTheirSum()
    {
        var craps = CasinoFrame.Wallet(Result(CasinoGame.Craps, "Rolled 3 + 4 · Pass line wins"), CasinoGame.Craps);
        Assert.Equal(new[] { 3, 4 }, craps.Dice);
        var sic = CasinoFrame.Wallet(Result(CasinoGame.SicBo, "2 + 5 + 6 = 13 · Big"), CasinoGame.SicBo);
        Assert.Equal(new[] { 2, 5, 6 }, sic.Dice);
    }
    [Fact]
    public void ReelsAndKenoRevealTheRecordedOutcome()
    {
        var slots = CasinoFrame.Wallet(Result(CasinoGame.Slots, "Cherry  ·  Bell  ·  Seven"), CasinoGame.Slots);
        Assert.Equal(new[] { "Cherry", "Bell", "Seven" }, slots.Reels);
        var keno = CasinoFrame.Wallet(Result(CasinoGame.Keno, "2/4 matched · Draw: 1, 7, 21, 35"), CasinoGame.Keno, picks: "7 21 40 66");
        Assert.Equal(new[] { 1, 7, 21, 35 }, keno.Draw);
        Assert.Equal(new[] { 7, 21, 40, 66 }, keno.Picks);
    }
    [Fact]
    public void FoldedReplayNeverInventsTheUnseenOpponentHand()
    {
        var wallet = DockCasino.BeginHoldem(new(1000, 1000, null, []), 10, [2, 0, 17, 12, 3, 11, 10, 9, 4, 16, 5, 32]);
        var hand = wallet.Round!.Poker!;
        wallet = DockCasino.ContinueHoldem(wallet, hand.Id, hand.Turn, HoldemMove.Fold);
        var entry = Assert.Single(wallet.History);
        var frame = CasinoFrame.Replay(entry, entry.Replay!.Steps.Length - 1);
        Assert.All(frame.Dealer, value => Assert.Null(value));
        Assert.Empty(frame.Board);
        Assert.Equal(entry.Returned - entry.Stake, frame.Net);
    }
}
