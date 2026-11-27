using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace WindowsDock;

public partial class DashboardWindow
{
    private static readonly (CasinoGame Game, string Name, string Mark, string Rules, string[] Bets)[] CasinoTables =
    [
        (CasinoGame.Blackjack, "Blackjack", "21", "Hit or stand. Dealer stands on soft 17. Blackjack pays 3:2.", []),
        (CasinoGame.EuropeanRoulette, "European roulette", "0", "Single zero. A straight number pays 35:1.", ["Red", "Black", "Even", "Odd", "Number"]),
        (CasinoGame.AmericanRoulette, "American roulette", "00", "Double zero. A straight number pays 35:1.", ["Red", "Black", "Even", "Odd", "Number"]),
        (CasinoGame.Baccarat, "Baccarat", "B", "Eight decks. Banker wins have a 5% commission. Tie pays 8:1.", ["Player", "Banker", "Tie"]),
        (CasinoGame.Slots, "Slots", "7", "Three reels. Match all three symbols to win; rarer symbols pay more.", []),
        (CasinoGame.Craps, "Craps", "⚂", "Pass line only. Roll again to make your point before a seven.", []),
        (CasinoGame.SicBo, "Sic bo", "⚄", "Big or small pays 1:1 and loses on a triple. Any triple pays 24:1.", ["Small", "Big", "Any triple"]),
        (CasinoGame.Keno, "Keno", "80", "Choose four numbers from 1 to 80. Match at least two in a 20-number draw.", []),
        (CasinoGame.VideoPoker, "Video poker", "J", "9/6 Jacks or Better. Hold any cards, then draw once.", []),
        (CasinoGame.ThreeCardPoker, "Three-card poker", "3", "Ante only. Playing needs a matching wager. Dealer qualifies with queen high.", []),
        (CasinoGame.Holdem, "Texas Hold’em", "♠", "Heads-up no-limit, alternating blinds, four betting streets. Both seats start each hand with up to 100 big blinds.", [])
    ];

    private CasinoGame casinoLast = CasinoGame.Blackjack;
    private string casinoStake = "10";
    private int casinoExtra = -1;

    private void ShowCasino() => OpenCasinoRoom(CasinoRoom.Lobby);
    private void ShowCasino(CasinoGame? initial) => OpenCasinoRoom(initial.HasValue ? CasinoRoom.Table : CasinoRoom.Lobby, initial);
    private FrameworkElement CasinoGameStage(bool recordsOnly = false)
    {
        var wallet = DockCasino.Load();
        string? bet = null;
        var numbers = "";
        var holds = new HashSet<int>();
        var resetArmed = false;

        var tiles = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
        var felt = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(0), MinHeight = 240 };
        var controls = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        var status = Text("", 12, bad);
        status.TextWrapping = TextWrapping.Wrap;
        var extraTabs = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        var extra = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        var layout = new StackPanel();
        if (!recordsOnly) { layout.Children.Add(tiles); layout.Children.Add(felt); layout.Children.Add(status); layout.Children.Add(controls); }
        layout.Children.Add(extraTabs);
        layout.Children.Add(extra);
        var motion = new CasinoMotion(layout);
        CasinoTableVisual? scene = null;
        var renderVersion = 0;
        var extraTab = casinoExtra;
        Render();
        return layout;
        void Commit(Func<CasinoWallet, CasinoWallet> change, int expectedVersion = -1)
        {
            if (motion.Busy || expectedVersion >= 0 && expectedVersion != renderVersion) return;
            try
            {
                var previous = wallet;
                wallet = DockCasino.Update(change);
                status.Text = "";
                holds.Clear();
                Render();
                casinoRefreshWallet?.Invoke();
                var changed = previous.Round != wallet.Round || previous.History.FirstOrDefault()?.At != wallet.History.FirstOrDefault()?.At;
                if (scene != null && changed)
                {
                    var target = scene;
                    controls.IsEnabled = felt.IsEnabled = false;
                    motion.Play(target, CasinoFrame.Wallet(previous, casinoLast), wallet.Instant, () =>
                    {
                        if (scene == target) controls.IsEnabled = felt.IsEnabled = true;
                    });
                }
            }
            catch (Exception error) when (error is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException)
            { status.Text = error.Message; }
        }
        void Render()
        {
            motion.Stop();
            renderVersion++;
            var round = wallet.Round;
            if (round != null)
                casinoLast = round.Game;
            var table = CasinoTables.First(item => item.Game == casinoLast);
            if (bet == null || !table.Bets.Contains(bet))
                bet = table.Bets.FirstOrDefault();
            if (!recordsOnly) RenderTiles(round);
            if (!recordsOnly) RenderFelt(table, round);
            if (!recordsOnly) RenderControls(table, round);
            RenderExtraTabs();
            RenderExtra();
        }

        void RenderTiles(CasinoRound? round)
        {
            tiles.Children.Clear();
            var row = new DockPanel();
            var choose = new ComboBox { ItemsSource = CasinoTables.Select(item => item.Name).ToArray(),
                SelectedIndex = Array.FindIndex(CasinoTables, item => item.Game == casinoLast), Width = 200, IsEnabled = round == null };
            AutomationProperties.SetName(choose, "Casino table");
            choose.SelectionChanged += (_, _) =>
            {
                if (choose.SelectedIndex < 0 || wallet.Round != null) return;
                casinoLast = CasinoTables[choose.SelectedIndex].Game;
                OpenCasinoRoom(CasinoRoom.Table, casinoLast);
            };
            DockPanel.SetDock(choose, Dock.Right);
            row.Children.Add(choose);
            var rules = Text(CasinoTables.First(item => item.Game == casinoLast).Rules, 12, AssistantSecondary);
            rules.TextWrapping = TextWrapping.Wrap;
            rules.Margin = new Thickness(0, 4, 18, 0);
            row.Children.Add(rules);
            tiles.Children.Add(row);
        }
        void RenderFelt((CasinoGame Game, string Name, string Mark, string Rules, string[] Bets) table, CasinoRound? round)
        {
            var version = renderVersion;
            var body = new StackPanel();
            var actions = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            if (round is { Poker: { } poker })
            {
                var hand = new StackPanel();
                PopulatePokerHand(round, poker, hand, actions, (move, amount) => Commit(current =>
                    DockCasino.ContinueHoldem(current, poker.Id, poker.Turn, move, amount?.Invoke() ?? 0), version));
                scene = (CasinoTableVisual)hand.Children.OfType<Viewbox>().First().Child;
                body.Children.Add(hand);
            }
            else
            {
                scene = new CasinoTableVisual(CasinoFrame.Wallet(wallet, table.Game, holds, numbers), CasinoFelt(wallet.Theme));
                scene.HoldToggled += index =>
                {
                    if (motion.Busy || version != renderVersion) return;
                    if (!holds.Remove(index)) holds.Add(index);
                    Render();
                };
                body.Children.Add(CasinoSceneBox(scene));
            }
            if (round != null && round.Poker == null)
            {
                string[] moves = round.Game switch
                {
                    CasinoGame.Blackjack => ["Hit", "Stand"], CasinoGame.Craps => ["Roll"],
                    CasinoGame.VideoPoker => ["Draw"],
                    CasinoGame.Holdem => [round.Point switch { 0 => "Flop", 3 => "Turn", 4 => "River", _ => "Showdown" }, "Fold"],
                    _ => ["Play", "Fold"]
                };
                for (var index = 0; index < moves.Length; index++)
                {
                    var move = moves[index];
                    var button = ActionButton(move, () => Commit(current => DockCasino.Continue(current, move, holds.ToHashSet()), version));
                    MarkPrimary(button, index == 0);
                    button.Margin = new Thickness(0, 0, 9, 0);
                    actions.Children.Add(button);
                }
            }
            if (actions.Children.Count > 0) body.Children.Add(actions);
            if (round == null && wallet.History.FirstOrDefault() is { } entry && entry.Game == table.Game)
            {
                var result = Text(entry.Detail, 12, AssistantSecondary);
                result.TextWrapping = TextWrapping.Wrap;
                result.Margin = new Thickness(0, 8, 0, 0);
                body.Children.Add(result);
                if (entry.Replay != null) body.Children.Add(QuietButton("Review this poker hand", () => ReviewCasinoHand(0, entry.At)));
            }
            felt.Child = body;
        }
        void RenderControls((CasinoGame Game, string Name, string Mark, string Rules, string[] Bets) table, CasinoRound? round)
        {
            controls.Children.Clear();
            var expectedVersion = renderVersion;
            controls.Margin = new Thickness(0, round == null ? 12 : 0, 0, 0);
            if (round != null)
                return;
            var stakeRow = new WrapPanel();
            var stakeLabel = Text(table.Game == CasinoGame.Holdem ? "Big blind" : "Stake", 12, AssistantSecondary);
            stakeLabel.VerticalAlignment = VerticalAlignment.Center;
            stakeLabel.Width = 64;
            stakeRow.Children.Add(stakeLabel);
            var custom = Field("Chips to wager", 6);
            custom.Text = casinoStake;
            custom.Width = 74;
            custom.VerticalAlignment = VerticalAlignment.Center;
            custom.TextChanged += (_, _) => casinoStake = custom.Text;
            foreach (var amount in new[] { "5", "10", "25", "50", "100" })
                stakeRow.Children.Add(ChipButton(amount, custom));
            stakeRow.Children.Add(custom);
            controls.Children.Add(stakeRow);

            if (table.Bets.Length > 0)
                controls.Children.Add(Row("Bet", Segmented("Casino bet", table.Bets, Array.IndexOf(table.Bets, bet ?? ""), index =>
                {
                    bet = table.Bets[index];
                    Render();
                })));
            if (table.Game == CasinoGame.Keno || bet == "Number")
            {
                var pick = Field(table.Game == CasinoGame.Keno ? "Four numbers, such as 7, 21, 40, 66" : "A number on the wheel", 40);
                pick.Text = numbers;
                pick.Width = 260;
                pick.TextChanged += (_, _) => numbers = pick.Text;
                controls.Children.Add(Row(table.Game == CasinoGame.Keno ? "Numbers" : "Number", pick));
            }
            if (table.Game == CasinoGame.Holdem)
            {
                var opponents = DockCasino.Opponents;
                var chosen = DockCasino.Opponent(wallet.Opponent);
                var rival = Segmented("Poker opponent", opponents.Select(item => item.Name).ToArray(),
                    opponents.ToList().IndexOf(chosen), index => Commit(current => current with { Opponent = opponents[index].Id }));
                var note = Text($"{chosen.Style} · {chosen.Profile}", 11.5, AssistantFaint);
                note.TextWrapping = TextWrapping.Wrap;
                note.Margin = new Thickness(0, 4, 0, 0);
                controls.Children.Add(Row("Opponent", new StackPanel { Children = { rival, note } }));
            }

            var go = new WrapPanel { Margin = new Thickness(64, 12, 0, 0) };
            var place = ActionButton(table.Game == CasinoGame.Holdem ? "Deal hand" : "Place bet", () => Commit(current =>
                DockCasino.Begin(current, table.Game, ParseChips(casinoStake), bet ?? "", numbers), expectedVersion));
            MarkPrimary(place, true);
            place.Margin = new Thickness(0, 0, 8, 0);
            go.Children.Add(place);
            if (table.Game == CasinoGame.Slots)
                go.Children.Add(QuietButton("Spin five times", () => Commit(current =>
                {
                    var amount = ParseChips(casinoStake);
                    if (amount < 1 || current.Balance < amount * 5)
                        throw new ArgumentException("Keep enough chips to cover all five spins.");
                    for (var spin = 0; spin < 5; spin++)
                        current = DockCasino.Begin(current, CasinoGame.Slots, amount, "", "");
                    return current;
                })));
            if (table.Game == CasinoGame.Holdem)
                go.Children.Add(QuietButton("Hold’em tournament", ShowPokerTournament));
            controls.Children.Add(go);
        }

        Button ChipButton(string amount, TextBox custom)
        {
            var selected = casinoStake == amount;
            var face = new CasinoChipVisual(ParseChips(amount)) { Width = 43, Height = 43 };
            var chip = PlainButton(face, $"Stake {amount} chips", () => { casinoStake = amount; custom.Text = amount; Render(); });
            chip.Padding = new Thickness(0);
            chip.Margin = new Thickness(0, 0, 6, 0);
            chip.Opacity = selected ? 1 : .65;
            if (selected) AutomationProperties.SetItemStatus(chip, "Selected");
            return chip;
        }
        FrameworkElement Row(string label, FrameworkElement control)
        {
            var row = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
            var caption = Text(label, 12, AssistantSecondary);
            caption.Width = 64;
            caption.VerticalAlignment = VerticalAlignment.Top;
            caption.Margin = new Thickness(0, 6, 0, 0);
            row.Children.Add(caption);
            control.HorizontalAlignment = HorizontalAlignment.Left;
            row.Children.Add(control);
            return row;
        }

        // Statistics, history and settings sit behind three small words under the table instead of folded sections.
        void RenderExtraTabs()
        {
            extraTabs.Children.Clear();
            string[] names = ["Statistics", "History", "Table settings"];
            for (var index = 0; index < names.Length; index++)
            {
                var tab = index;
                var on = extraTab == tab;
                var button = QuietButton(names[tab], () =>
                {
                    extraTab = extraTab == tab ? -1 : tab;
                    resetArmed = false;
                    RenderExtraTabs();
                    RenderExtra();
                });
                button.Foreground = on ? AssistantInk : AssistantSecondary;
                if (on)
                {
                    button.FontWeight = FontWeights.SemiBold;
                    AutomationProperties.SetItemStatus(button, "Open");
                }
                button.Margin = new Thickness(0, 0, 18, 0);
                extraTabs.Children.Add(button);
            }
        }

        void RenderExtra()
        {
            extra.Children.Clear();
            switch (extraTab)
            {
                case 0: RenderStatistics(); break;
                case 1: RenderHistory(); break;
                case 2: RenderSettings(); break;
            }
        }

        void RenderStatistics()
        {
            var stats = CasinoStats.For(wallet);
            var overall = stats.Overall;
            extra.Children.Add(Text($"{overall.Rounds} rounds · {overall.Wins} wins · {overall.Losses} losses · {overall.Pushes} pushes", 13, AssistantInk, true));
            extra.Children.Add(Text($"{overall.Net:+#,0.##;-#,0.##;0} chips net · {stats.BestWin:#,0.##} best win · {stats.LongestStreak} longest win streak",
                12, AssistantSecondary));
            var recent = wallet.History.Where(entry => entry.Game != null).Take(120).Reverse().ToArray();
            if (recent.Length > 0)
            {
                extra.Children.Add(Spaced(Text($"Net chips over the last {recent.Length} rounds", 11, AssistantFaint), 0, 10, 0, 3));
                extra.Children.Add(CasinoProgressPlot(recent));
            }
            var milestones = stats.Milestones();
            if (milestones.Length > 0)
                extra.Children.Add(Spaced(Text(string.Join(" · ", milestones), 12, AssistantInk), 0, 8));
            foreach (var game in CasinoTables.Where(item => stats.Tables.ContainsKey(item.Game)))
            {
                var record = stats.Tables[game.Game];
                extra.Children.Add(Text($"{game.Name} · {record.Wins}W {record.Losses}L {record.Pushes}P · {record.Net:+#,0.##;-#,0.##;0} chips",
                    12, AssistantSecondary));
            }
            foreach (var opponent in DockCasino.Opponents)
                if (stats.Rivals.TryGetValue(opponent.Id, out var record))
                    extra.Children.Add(Text($"vs {opponent.Name} · {record.Wins}W {record.Losses}L {record.Pushes}P", 12, AssistantSecondary));
        }

        void RenderHistory()
        {
            if (wallet.History.Length == 0)
                extra.Children.Add(Text("Nothing played yet.", 12, AssistantSecondary));
            foreach (var entry in wallet.History.Take(30))
            {
                var net = entry.Returned - entry.Stake;
                var line = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
                var amount = Text($"{net:+#,0.##;-#,0.##;0}", 12, net > 0 ? good : net < 0 ? bad : AssistantSecondary, true);
                DockPanel.SetDock(amount, Dock.Right);
                line.Children.Add(amount);
                var detail = Text(entry.Detail, 12, AssistantInk);
                detail.TextWrapping = TextWrapping.Wrap;
                line.Children.Add(detail);
                extra.Children.Add(line);
                if (entry.Moves is not { Length: > 0 } moves)
                    continue;
                var transcript = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(12, 0, 0, 6) };
                foreach (var move in moves)
                {
                    var step = Text(move, 11.5, AssistantSecondary);
                    step.TextWrapping = TextWrapping.Wrap;
                    transcript.Children.Add(step);
                }
                var toggle = QuietButton("Replay this hand");
                toggle.Margin = new Thickness(0, -2, 0, 2);
                toggle.Click += (_, _) =>
                {
                    if (entry.Replay != null) { ReviewCasinoHand(0, entry.At); return; }
                    var open = transcript.Visibility != Visibility.Visible;
                    transcript.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
                    toggle.Content = open ? "Hide the replay" : "Replay this hand";
                };
                extra.Children.Add(toggle);
                extra.Children.Add(transcript);
            }
        }

        void RenderSettings()
        {
            var themes = new WrapPanel();
            foreach (var preset in new[] { "Midnight", "Las Vegas", "Monte Carlo", "Neon", "Medieval" })
            {
                var swatch = new StackPanel { Orientation = Orientation.Horizontal };
                swatch.Children.Add(new Ellipse { Width = 12, Height = 12, Fill = new SolidColorBrush(CasinoFelt(preset)),
                    Stroke = AssistantRule, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center });
                swatch.Children.Add(new TextBlock { Text = preset, VerticalAlignment = VerticalAlignment.Center });
                var choice = MakeButton(swatch, $"{preset} table", () => Commit(current => current with { Theme = preset }));
                choice.Margin = new Thickness(0, 0, 6, 6);
                if (wallet.Theme == preset)
                    choice.Tag = "Selected";
                themes.Children.Add(choice);
            }
            extra.Children.Add(SettingRow("Table colour", "Any other name picks a colour of its own.", null));
            extra.Children.Add(themes);
            var custom = Field("Your own table name", 80);
            custom.Width = 200;
            custom.Text = wallet.Theme;
            custom.KeyDown += (_, args) =>
            {
                if (args.Key == Key.Enter)
                    Commit(current => current with { Theme = DockDeskspaces.Label(custom.Text) });
            };
            extra.Children.Add(new WrapPanel { Children = { custom, QuietButton("Use this name", () =>
                Commit(current => current with { Theme = DockDeskspaces.Label(custom.Text) })) } });

            var instant = Switch("Reveal results instantly", wallet.Instant);
            instant.Checked += (_, _) => Commit(current => current with { Instant = true });
            instant.Unchecked += (_, _) => Commit(current => current with { Instant = false });
            extra.Children.Add(SettingRow("Reveal results instantly", "Skips dealing, wheel, reel and payout motion. Windows animation settings are also respected.", instant));
            var bonus = ActionButton("Claim", () => Commit(current => DockCasino.Claim(current, DateOnly.FromDateTime(DateTime.Now))));
            extra.Children.Add(SettingRow("Daily 100 chips", "Once a day.", bonus));

            var startingChips = Field("Starting chips", 6);
            startingChips.Text = "1000";
            startingChips.Width = 74;
            var reset = ActionButton(resetArmed ? "Yes, reset" : "Reset wallet", () =>
            {
                if (!resetArmed)
                {
                    resetArmed = true;
                    RenderExtra();
                    return;
                }
                resetArmed = false;
                Commit(current => DockCasino.Reset(current, ParseChips(startingChips.Text)));
            });
            if (resetArmed)
                reset.Foreground = bad;
            var resetControls = new StackPanel { Orientation = Orientation.Horizontal, Children = { startingChips, reset } };
            reset.Margin = new Thickness(6, 0, 0, 0);
            extra.Children.Add(SettingRow("Start over", resetArmed
                ? "This clears your balance, history and statistics. Click again to confirm."
                : "Sets a new balance and clears history and statistics.", resetControls, last: true));
        }
    }

    private static T Spaced<T>(T element, double left, double top, double right = 0, double bottom = 0) where T : FrameworkElement
    {
        element.Margin = new Thickness(left, top, right, bottom);
        return element;
    }

    /// <summary>A playing card: face up with its rank and suit, face down, or an empty place still to be dealt.</summary>
    private Border PlayingCard(int? card, bool faceDown = false, bool small = false)
    {
        var face = new Border { Width = small ? 34 : 60, Height = small ? 47 : 83, Margin = new Thickness(0, 0, 7, 0),
            Child = new CasinoCardVisual(card, faceDown) };
        AutomationProperties.SetName(face, faceDown ? "Face-down card" : card.HasValue ? DockCasino.Card(card.Value) : "Card still to come");
        return face;
    }

    private static Viewbox CasinoSceneBox(CasinoTableVisual scene) => new() { Child = scene, Stretch = Stretch.Uniform,
        StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Center, MaxHeight = 400 };
    private void PopulatePokerHand(CasinoRound round, HoldemHand poker, StackPanel hand, WrapPanel choices,
        Action<HoldemMove, Func<decimal>?> move, decimal? playerStack = null, decimal? rivalStack = null)
    {
        var limits = DockCasino.HoldemLimits(poker);
        var frame = CasinoFrame.Hand(round, poker);
        if (playerStack.HasValue) frame = frame with { PlayerStack = playerStack };
        if (rivalStack.HasValue) frame = frame with { RivalStack = rivalStack };
        hand.Children.Add(CasinoSceneBox(new CasinoTableVisual(frame, CasinoFelt(DockCasino.Load().Theme))));
        var last = Text(poker.Moves.LastOrDefault() ?? "Your turn", 12, AssistantSecondary);
        last.TextWrapping = TextWrapping.Wrap;
        last.Margin = new Thickness(0, 6, 0, 0);
        hand.Children.Add(last);
        var call = limits.Call == 0 ? "Check" : $"Call {limits.Call:#,0}";
        var first = ActionButton(call, () => move(limits.Call == 0 ? HoldemMove.Check : HoldemMove.Call, null));
        MarkPrimary(first, true);
        AddMove(first);
        if (limits.CanRaise)
        {
            var raise = Field("Poker bet or raise total", 9);
            raise.Width = 80;
            raise.Text = limits.MinimumTo.ToString(CultureInfo.CurrentCulture);
            AddMove(raise);
            AddMove(ActionButton(poker.RivalStreet == 0 ? "Bet" : "Raise to", () =>
                move(HoldemMove.Raise, () => ParseChips(raise.Text))));
            AddMove(QuietButton("All in", () => move(HoldemMove.Raise, () => limits.MaximumTo)));
        }
        AddMove(QuietButton("Fold", () => move(HoldemMove.Fold, null)));

        void AddMove(FrameworkElement control)
        {
            control.Margin = new Thickness(0, 5, 9, 4);
            choices.Children.Add(control);
        }
    }

    private Border PokerCard(int? card, bool firstBoardCard = false)
    {
        var face = PlayingCard(card);
        face.Margin = new Thickness(firstBoardCard ? 14 : 0, 0, 5, 0);
        return face;
    }

    private FrameworkElement CasinoProgressPlot(CasinoEntry[] rounds)
    {
        const double width = 560;
        const double height = 81;
        var values = new decimal[rounds.Length + 1];
        for (var index = 0; index < rounds.Length; index++)
            values[index + 1] = values[index] + rounds[index].Returned - rounds[index].Stake;
        var ceiling = values.Max();
        var range = Math.Max(1, ceiling - values.Min());
        double Y(decimal net) => 6 + (height - 12) * (double)((ceiling - net) / range);
        var graph = new Canvas { Width = width, Height = height, Background = assistantInset };
        graph.Children.Add(new Line { X1 = 8, X2 = width - 8, Y1 = Y(0), Y2 = Y(0), Stroke = AssistantRule });
        graph.Children.Add(new Polyline { Stroke = AccentFill, StrokeThickness = 2,
            Points = new PointCollection(values.Select((total, index) => new Point(8 + (width - 16) * index / rounds.Length, Y(total)))) });
        return new Viewbox { Child = graph, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly,
            HorizontalAlignment = HorizontalAlignment.Left };
    }

    private static decimal ParseChips(string text) => decimal.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var chips)
        ? chips : throw new ArgumentException("Enter a whole number of chips.");

    private static Color CasinoFelt(string theme) => theme switch
    {
        "Midnight" => Color.FromRgb(16, 36, 28),
        "Las Vegas" => Color.FromRgb(70, 30, 28),
        "Monte Carlo" => Color.FromRgb(20, 58, 44),
        "Neon" => Color.FromRgb(48, 28, 66),
        "Medieval" => Color.FromRgb(52, 42, 24),
        _ => CustomFelt(SHA256.HashData(Encoding.UTF8.GetBytes(theme)))
    };

    private static Color CustomFelt(byte[] hash) =>
        Color.FromRgb((byte)(18 + hash[0] % 40), (byte)(18 + hash[1] % 40), (byte)(18 + hash[2] % 40));
}
