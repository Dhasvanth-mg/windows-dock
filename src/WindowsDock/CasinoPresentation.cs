using System.Globalization;
using System.Text.RegularExpressions;

namespace WindowsDock;

internal sealed record CasinoFrame(CasinoGame Game, int[] Player, int?[] Dealer, int[] Board,
    string Rival = "Dealer", decimal Pot = 0, decimal? PlayerStack = null, decimal? RivalStack = null,
    bool Button = false, bool Live = false, Guid? HandId = null, string Street = "", string Detail = "",
    decimal? Net = null, int[]? Dice = null, string[]? Reels = null, int? Wheel = null, int[]? Draw = null,
    int[]? Picks = null, int[]? Held = null)
{
    private static readonly Regex Tokens = new(@"(10|[A2-9JQK])([♠♥♣♦])", RegexOptions.Compiled);
    internal static int[] Cards(string value) => Tokens.Matches(value).Select(match =>
        "♠♥♣♦".IndexOf(match.Groups[2].Value[0]) * 13 + Array.IndexOf("A 2 3 4 5 6 7 8 9 10 J Q K".Split(' '), match.Groups[1].Value)).ToArray();

    internal static CasinoFrame Hand(CasinoRound round, HoldemHand poker) => new(CasinoGame.Holdem, round.Cards,
        [null, null], round.Deck.Take(round.Point).ToArray(), DockCasino.Opponent(poker.Rival).Name, poker.Pot,
        poker.Stack - poker.PlayerTotal, poker.Stack - poker.RivalTotal, poker.PlayerOnButton, true, poker.Id,
        DockCasino.HoldemStreet(round.Point), poker.Moves.LastOrDefault() ?? "");

    internal static CasinoFrame Replay(CasinoEntry entry, int step)
    {
        var replay = entry.Replay!;
        var frame = replay.Steps[Math.Clamp(step, 0, replay.Steps.Length - 1)];
        var last = step >= replay.Steps.Length - 1;
        return new(CasinoGame.Holdem, replay.Player,
            last && replay.RevealedRival != null ? replay.RevealedRival.Select(value => (int?)value).ToArray() : [null, null],
            replay.Board.Take(frame.BoardCount).ToArray(), entry.Rival is { } rival ? DockCasino.Opponent(rival).Name : "Opponent",
            frame.Pot, Street: DockCasino.HoldemStreet(frame.BoardCount), Detail: frame.Detail,
            Net: last ? entry.Returned - entry.Stake : null);
    }

    internal static CasinoFrame Wallet(CasinoWallet wallet, CasinoGame game, IReadOnlySet<int>? held = null, string picks = "")
    {
        var chosen = picks.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries)
            .Select(value => int.TryParse(value, out var number) ? number : 0).Where(value => value is > 0 and <= 80).Distinct().ToArray();
        if (wallet.Round is { } round)
        {
            if (round.Poker is { } poker) return Hand(round, poker);
            if (round.Game == CasinoGame.Craps) return new(round.Game, [], [], [], Pot: round.Stake, Live: true,
                Detail: "Point " + round.Point, Dice: round.Cards);
            return new(round.Game, round.Cards,
                round.Game == CasinoGame.Blackjack ? [round.Dealer[0], null] : round.Dealer.Select(_ => (int?)null).ToArray(),
                round.Game == CasinoGame.Holdem ? round.Deck.Take(round.Point).ToArray() : [], Pot: round.Stake,
                Live: true, Detail: round.Game == CasinoGame.VideoPoker ? "Choose the cards to hold" : "Your move",
                Held: held?.ToArray());
        }
        if (wallet.History.FirstOrDefault() is not { } entry || entry.Game != game)
            return new(game, [], [], [], Detail: "Ready when you are", Picks: chosen);
        if (entry.Replay is { Steps.Length: > 0 } replay) return Replay(entry, replay.Steps.Length - 1);
        var segments = entry.Detail.Split('·', StringSplitOptions.TrimEntries);
        var player = Cards(entry.Detail);
        int?[] dealer = [];
        if (game is CasinoGame.Blackjack or CasinoGame.Baccarat && segments.Length >= 3)
        {
            player = Cards(segments[1]);
            dealer = Cards(segments[2]).Select(value => (int?)value).ToArray();
        }
        else if (game == CasinoGame.ThreeCardPoker && entry.Detail.Contains(" vs ", StringComparison.Ordinal))
        {
            var hands = entry.Detail.Split(" vs ", StringSplitOptions.None);
            player = Cards(hands[0]);
            dealer = Cards(hands[1]).Select(value => (int?)value).ToArray();
        }
        var dice = game is CasinoGame.Craps or CasinoGame.SicBo
            ? Regex.Matches(entry.Detail.Split('·')[0], @"\b[1-6]\b").Take(game == CasinoGame.Craps ? 2 : 3)
                .Select(match => int.Parse(match.Value, CultureInfo.InvariantCulture)).ToArray() : [];
        int? wheel = game is CasinoGame.EuropeanRoulette or CasinoGame.AmericanRoulette
            ? segments[0] == "00" ? 37 : int.TryParse(segments[0], out var pocket) && pocket is >= 0 and <= 36 ? pocket : null : null;
        var draw = game == CasinoGame.Keno && entry.Detail.Contains("Draw:", StringComparison.Ordinal)
            ? entry.Detail.Split("Draw:")[1].Split(',', StringSplitOptions.TrimEntries).Select(value => int.Parse(value, CultureInfo.InvariantCulture)).ToArray() : [];
        return new(game, player, dealer, [], Street: "Result", Detail: entry.Detail, Net: entry.Returned - entry.Stake,
            Dice: dice, Reels: game == CasinoGame.Slots ? segments : [], Wheel: wheel, Draw: draw, Picks: chosen);
    }
}
