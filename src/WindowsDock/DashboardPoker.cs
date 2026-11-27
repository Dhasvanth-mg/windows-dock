using System.Threading;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WindowsDock;

public partial class DashboardWindow
{
    private void ShowPokerLobby() => OpenCasinoRoom(CasinoRoom.Poker);
    private void ShowPokerPractice() => OpenCasinoRoom(CasinoRoom.Practice);
    private void ShowPokerReview() => OpenCasinoRoom(CasinoRoom.Review);
    private int casinoReviewMode;
    private DateTimeOffset? casinoReviewAt;
    private void ReviewCasinoHand(int mode, DateTimeOffset? at = null)
    { casinoReviewMode = mode; casinoReviewAt = at; ShowPokerReview(); }
    private FrameworkElement PokerPracticeStage(CancellationToken closed)
    {
        var content = new StackPanel();
        var motion = new CasinoMotion(content);
        CasinoTableVisual? scene = null;
        var wallet = DockPokerPractice.Load();
        var setup = new StackPanel();
        var stage = new StackPanel();
        var status = Text("", 12, AssistantSecondary);
        status.TextWrapping = TextWrapping.Wrap;
        var rival = new ComboBox { ItemsSource = DockCasino.Opponents, DisplayMemberPath = nameof(HoldemOpponent.Name),
            SelectedItem = DockCasino.Opponent(wallet.Opponent) };
        AutomationProperties.SetName(rival, "Practice opponent");
        var deal = ActionButton("Deal practice hand");
        var refill = QuietButton("Refill practice chips");
        setup.Children.Add(Labeled("Opponent", rival));
        setup.Children.Add(new WrapPanel { Children = { deal, refill } });
        content.Children.Add(stage);
        content.Children.Add(setup);
        content.Children.Add(status);
        deal.Click += (_, _) => Save(current =>
        {
            if (current.Round != null)
                throw new ArgumentException("Finish the current practice hand.");
            var choice = (HoldemOpponent)rival.SelectedItem;
            return DockCasino.BeginHoldem(current with { Opponent = choice.Id }, 10, DockCasino.Shuffle(52));
        });
        refill.Click += (_, _) => Save(DockPokerPractice.Refill);
        Render();
        return content;

        void Save(Func<CasinoWallet, CasinoWallet> edit)
        {
            if (motion.Busy) return;
            try
            {
                var before = CasinoFrame.Wallet(wallet, CasinoGame.Holdem);
                wallet = DockPokerPractice.Update(edit);
                status.Text = "";
                Render();
                if (scene != null)
                {
                    content.IsEnabled = false;
                    motion.Play(scene, before, DockCasino.Load().Instant, () => content.IsEnabled = true);
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            { status.Text = error.Message; }
        }
        void Render()
        {
            motion.Stop();
            stage.Children.Clear();
            var table = new StackPanel { Children = { Text($"{wallet.Balance:#,0} practice chips", 19, AssistantInk, true) } };
            stage.Children.Add(Card(table));
            setup.Visibility = wallet.Round == null ? Visibility.Visible : Visibility.Collapsed;
            if (wallet.Round is not { Poker: { } poker } round)
            {
                scene = new CasinoTableVisual(CasinoFrame.Wallet(wallet, CasinoGame.Holdem), CasinoFelt(DockCasino.Load().Theme));
                table.Children.Add(CasinoSceneBox(scene));
                var result = Text(wallet.History.FirstOrDefault()?.Detail ?? "Play a heads-up hand with a 10-chip big blind.", 12, AssistantSecondary);
                result.TextWrapping = TextWrapping.Wrap;
                table.Children.Add(result);
                if (wallet.History.FirstOrDefault()?.Replay != null)
                    table.Children.Add(QuietButton("Review this practice hand", () => ReviewCasinoHand(2, wallet.History[0].At)));
                return;
            }
            table.Children.Add(Text($"{DockCasino.HoldemStreet(round.Point)} · {poker.Pot:#,0} in pot", 14, AssistantInk, true));
            var hand = new StackPanel();
            var choices = new WrapPanel();
            PopulatePokerHand(round, poker, hand, choices, (move, amount) => Save(current =>
                DockCasino.ContinueHoldem(current, poker.Id, poker.Turn, move, amount?.Invoke() ?? 0)));
            scene = (CasinoTableVisual)hand.Children.OfType<Viewbox>().First().Child;
            table.Children.Add(hand);
            table.Children.Add(choices);
            var call = DockCasino.HoldemLimits(poker).Call;
            var potOdds = call > 0 ? $"Pot odds for this call · {call / (poker.Pot + call):P1} break-even equity if betting ends here." :
                "Checking costs zero chips.";
            table.Children.Add(Text(potOdds, 12, AssistantSecondary));
            var resultText = Text("", 12, AssistantInk);
            resultText.TextWrapping = TextWrapping.Wrap;
            var calculate = QuietButton("Estimate showdown equity");
            calculate.Click += async (_, _) =>
            {
                calculate.IsEnabled = false;
                resultText.Text = "Calculating from your cards and the visible board…";
                var publicBoard = round.Deck.Take(round.Point).ToArray();
                try
                {
                    var result = await Task.Run(() => DockPokerPractice.Estimate(round.Cards, publicBoard, closed), closed);
                    if (closed.IsCancellationRequested || wallet.Round?.Poker is not { } current ||
                        current.Id != poker.Id || current.Turn != poker.Turn)
                        return;
                    resultText.Text = $"{result.Equity:P1} showdown equity against random hole cards · " +
                        (result.Exact ? $"All {result.Trials:N0} combinations" : $"{result.Trials:N0} simulated runouts");
                }
                catch (OperationCanceledException) when (closed.IsCancellationRequested) { }
                finally { calculate.IsEnabled = !closed.IsCancellationRequested; }
            };
            table.Children.Add(calculate);
            table.Children.Add(resultText);
        }
    }

    private FrameworkElement PokerReviewStage(CancellationToken closed)
    {
        var content = new StackPanel();
        var window = this;
        var motion = new CasinoMotion(content);
        CasinoFrame? priorFrame = null;
        var source = new ComboBox { ItemsSource = new[] { "Cash", "Tournament", "Practice" }, SelectedIndex = casinoReviewMode };
        var hands = new ComboBox { DisplayMemberPath = nameof(PokerReviewItem.Label) };
        AutomationProperties.SetName(source, "Hand source");
        AutomationProperties.SetName(hands, "Completed hand");
        var body = new StackPanel();
        var navigation = new WrapPanel();
        var timer = new DispatcherTimer(DispatcherPriority.Background, window.Dispatcher) { Interval = TimeSpan.FromMilliseconds(1000) };
        var step = 0;
        content.Children.Add(Labeled("Mode", source));
        content.Children.Add(Labeled("Hand", hands));
        content.Children.Add(body);
        content.Children.Add(navigation);
        source.SelectionChanged += (_, _) => { casinoReviewMode = source.SelectedIndex; casinoReviewAt = null; priorFrame = null; Reload(); };
        hands.SelectionChanged += (_, _) => { timer.Stop(); step = 0; Render(); };
        timer.Tick += (_, _) => Next();
        content.IsVisibleChanged += (_, _) => { if (!content.IsVisible) timer.Stop(); };
        closed.Register(() => window.Dispatcher.InvokeAsync(() => timer.Stop()));
        content.Unloaded += (_, _) => timer.Stop();
        Reload();
        return content;

        void Reload()
        {
            var played = source.SelectedIndex switch
            {
                1 => DockPokerTournament.Load().Replays ?? [],
                2 => DockPokerPractice.Load().History,
                _ => DockCasino.Load().History
            };
            var rows = played.Where(entry => entry.Game == CasinoGame.Holdem).Take(80)
                .Select(entry => new PokerReviewItem($"{entry.At.LocalDateTime:MMM d · HH:mm} · " +
                    $"{(entry.Rival is { } rival ? DockCasino.Opponent(rival).Name : "Hold’em")} · {entry.Returned - entry.Stake:+#,0.##;-#,0.##;0}",
                    entry)).ToArray();
            hands.ItemsSource = rows;
            var selected = casinoReviewAt.HasValue ? Array.FindIndex(rows, item => item.Entry.At == casinoReviewAt.Value) : 0;
            hands.SelectedIndex = rows.Length == 0 ? -1 : Math.Max(0, selected);
            Render();
        }

        void Next()
        {
            if (hands.SelectedItem is not PokerReviewItem { Entry.Replay: { } replay })
                return;
            step = Math.Min(step + 1, replay.Steps.Length - 1);
            if (step == replay.Steps.Length - 1)
                timer.Stop();
            Render();
        }

        void Render()
        {
            body.Children.Clear();
            navigation.Children.Clear();
            if (hands.SelectedItem is not PokerReviewItem row)
            {
                body.Children.Add(Text("No completed hands in this mode yet.", 12, AssistantSecondary));
                return;
            }
            var entry = row.Entry;
            if (entry.Replay is not { Steps.Length: > 0 } replay)
            {
                foreach (var line in entry.Moves ?? [entry.Detail])
                    AddLine(body, line, 12, false);
                return;
            }
            var frame = replay.Steps[step];
            var last = step == replay.Steps.Length - 1;
            var layout = new StackPanel();
            AddLine(layout, $"{DockCasino.HoldemStreet(frame.BoardCount)} · {frame.Pot:#,0} in pot · {step + 1} of {replay.Steps.Length}", 14, true);
            var visualFrame = CasinoFrame.Replay(entry, step);
            var visual = new CasinoTableVisual(visualFrame, CasinoFelt(DockCasino.Load().Theme));
            layout.Children.Add(CasinoSceneBox(visual));
            motion.Play(visual, priorFrame, DockCasino.Load().Instant);
            priorFrame = visualFrame;
            AddLine(layout, frame.Detail, 14, true);
            body.Children.Add(Card(layout));
            AddControl("Restart", () => { timer.Stop(); step = 0; Render(); }, step > 0);
            AddControl("Previous action", () => { timer.Stop(); step--; Render(); }, step > 0);
            AddControl("Next action", () => { timer.Stop(); Next(); }, !last);
            AddControl(timer.IsEnabled ? "Pause replay" : "Play replay", () =>
            {
                if (timer.IsEnabled) timer.Stop();
                else
                {
                    if (last) step = 0;
                    timer.Start();
                }
                Render();
            }, replay.Steps.Length > 1);
        }

        void AddControl(string label, Action action, bool enabled)
        {
            var button = ActionButton(label, action);
            button.Margin = new Thickness(0, 5, 5, 0);
            button.IsEnabled = enabled;
            navigation.Children.Add(button);
        }

        void AddLine(Panel panel, string value, int size, bool strong)
        {
            var label = Text(value, size, strong ? AssistantInk : AssistantSecondary, strong);
            label.TextWrapping = TextWrapping.Wrap;
            label.Margin = new Thickness(0, 2, 0, 2);
            panel.Children.Add(label);
        }
    }

    private sealed record PokerReviewItem(string Label, CasinoEntry Entry);
}
