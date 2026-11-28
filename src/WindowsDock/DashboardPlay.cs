using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace WindowsDock;

public partial class DashboardWindow
{
    private const string ScoresFile = "games.json";
    private int playGame = Math.Clamp(DockData.Read<int?>("play-game.json") ?? 2, 0, 7);

    private UIElement PlayPage()
    {
        var scores = DockData.Read<GameScores>(ScoresFile) ?? new GameScores(0, 0);
        var page = FillPage(new DockPanel { LastChildFill = true });
        var bar = new DockPanel { Margin = new Thickness(0, -2, 0, 10) };
        var best = Text("", 12, AssistantSecondary);
        best.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(best, Dock.Right);
        bar.Children.Add(best);
        var stage = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch, Focusable = false };
        bar.Children.Add(Segmented("Game", ["Token snake", "Copycat", "Casino", "Pool", "Minesweeper", "Solitaire", "Chess", "Reversi"], playGame, index =>
        {
            playGame = index;
            SaveClassic("play-game.json", index);
            Mount();
        }));
        DockPanel.SetDock(bar, Dock.Top);
        page.Children.Add(bar);
        page.Children.Add(stage);
        Mount();
        return page;

        void Mount()
        {
            best.Text = playGame switch
            {
                0 => BestLine(scores.Snake, "token", "tokens"),
                1 => BestLine(scores.Copycat, "round", "rounds"),
                _ => ""
            };
            stage.Content = playGame switch { 0 => SnakeStage(Record), 1 => CopycatStage(Record), 3 => PoolStage(), 4 => MinesStage(), 5 => SolitaireStage(), 6 => ChessStage(), 7 => ReversiStage(), _ => CasinoStage() };
        }

        static string BestLine(int value, string one, string many) =>
            value == 0 ? "No best yet" : "Best: " + Plural(value, one, many);

        // Returns true when the score just set a new best.
        bool Record(int score)
        {
            var previous = playGame == 0 ? scores.Snake : scores.Copycat;
            if (score <= previous)
                return false;
            scores = playGame == 0 ? scores with { Snake = score } : scores with { Copycat = score };
            try { DockData.Save(ScoresFile, scores); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
            best.Text = playGame == 0 ? BestLine(scores.Snake, "token", "tokens") : BestLine(scores.Copycat, "round", "rounds");
            return true;
        }
    }

    private FrameworkElement SnakeStage(Func<int, bool> record)
    {
        var game = new SnakeGame();
        var board = new SnakeBoard(game, AccentFill, AssistantSecondary, assistantInset);
        var caption = Text("Space or click to start. Arrows or WASD to steer. The edges wrap around.", 13, AssistantSecondary);
        caption.HorizontalAlignment = HorizontalAlignment.Center;
        caption.VerticalAlignment = VerticalAlignment.Top;
        caption.Margin = new Thickness(0, 46, 0, 0);
        caption.IsHitTestVisible = false;
        var score = Text("", 12, AssistantSecondary);
        score.HorizontalAlignment = HorizontalAlignment.Left;
        score.VerticalAlignment = VerticalAlignment.Top;
        score.Margin = new Thickness(12, 8, 0, 0);
        score.IsHitTestVisible = false;
        var timer = new DispatcherTimer(DispatcherPriority.Input);
        var stage = new Grid { Focusable = true, FocusVisualStyle = null, Background = Brushes.Transparent };
        AutomationProperties.SetName(stage, "Token snake. Space starts, arrow keys steer.");
        stage.Children.Add(board);
        stage.Children.Add(score);
        stage.Children.Add(caption);

        timer.Tick += (_, _) =>
        {
            var previousScore = game.Score;
            board.PrepareStep();
            var alive = game.Step();
            score.Text = Plural(game.Score, "token", "tokens");
            if (!alive)
            {
                timer.Stop();
                var beaten = record(game.Score);
                caption.Text = (beaten ? "New best: " : "Ate ") + Plural(game.Score, "token", "tokens") +
                    (beaten ? ". " : " before tripping over yourself. ") + "Space to go again.";
                caption.Visibility = Visibility.Visible;
            }
            else
                timer.Interval = TimeSpan.FromMilliseconds(game.Interval);
            board.PresentStep(game.Score > previousScore, !alive);
            board.InvalidateVisual();
        };
        stage.MouseLeftButtonDown += (_, e) =>
        {
            stage.Focus();
            if (!timer.IsEnabled)
                Toggle();
            e.Handled = true;
        };
        stage.KeyDown += (_, e) =>
        {
            var turn = e.Key switch
            {
                Key.Left or Key.A => (-1, 0),
                Key.Right or Key.D => (1, 0),
                Key.Up or Key.W => (0, -1),
                Key.Down or Key.S => (0, 1),
                _ => (0, 0)
            };
            if (turn != (0, 0))
            {
                game.Turn(turn.Item1, turn.Item2);
                if (!timer.IsEnabled && !game.Over)
                    Toggle();
                e.Handled = true;
            }
            else if (e.Key is Key.Space or Key.Enter)
            {
                Toggle();
                e.Handled = true;
            }
        };
        // Leaving the page or hiding the dock pauses the round; nothing keeps ticking in the background.
        stage.Unloaded += (_, _) => timer.Stop();
        stage.IsVisibleChanged += (_, _) =>
        {
            if (!stage.IsVisible && timer.IsEnabled)
                Pause();
        };
        stage.IsHitTestVisibleChanged += (_, _) => { if (!stage.IsHitTestVisible && timer.IsEnabled) Pause(); };
        stage.Loaded += (_, _) => stage.Focus();
        return stage;

        void Toggle()
        {
            if (timer.IsEnabled)
            {
                Pause();
                return;
            }
            if (game.Over)
            {
                game = new SnakeGame();
                board.Game = game;
                score.Text = "";
            }
            caption.Visibility = Visibility.Collapsed;
            timer.Interval = TimeSpan.FromMilliseconds(game.Interval);
            timer.Start();
            board.InvalidateVisual();
        }

        void Pause()
        {
            timer.Stop();
            caption.Text = "Paused. Space to carry on.";
            caption.Visibility = Visibility.Visible;
        }
    }

    private FrameworkElement CopycatStage(Func<int, bool> record)
    {
        var game = new CopycatGame();
        var stage = new DockPanel { LastChildFill = true, Focusable = true, FocusVisualStyle = null, Background = Brushes.Transparent };
        AutomationProperties.SetName(stage, "Copycat. Repeat the order the assistants light up in. Keys 1 to 4 also work.");
        var footer = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        var start = PrimaryButton("Start");
        start.MinWidth = 72;
        DockPanel.SetDock(start, Dock.Right);
        footer.Children.Add(start);
        var line = Text("They light up in some order. You repeat it. Click them or press 1 to 4.", 13, AssistantSecondary);
        line.VerticalAlignment = VerticalAlignment.Center;
        line.TextWrapping = TextWrapping.Wrap;
        footer.Children.Add(line);
        DockPanel.SetDock(footer, Dock.Bottom);
        stage.Children.Add(footer);

        var listening = false;
        var paused = false;
        var pressBusy = false;
        CancellationTokenSource? turn = null;
        var row = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 };
        var tiles = new Border[CopycatGame.Players];
        var faces = new ScaleTransform[CopycatGame.Players];
        var lights = new SolidColorBrush[CopycatGame.Players];
        var lightVersions = new int[CopycatGame.Players];
        for (var index = 0; index < CopycatGame.Players; index++)
        {
            var player = index;
            var persona = AssistantPersonas.All[index];
            var portrait = PersonaPortrait(persona, 84);
            portrait.RenderTransformOrigin = new Point(.5, .6);
            portrait.RenderTransform = faces[index] = new ScaleTransform(1, 1);
            var name = Text(persona.Name, 13);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.Margin = new Thickness(0, 4, 0, 0);
            var key = Text((index + 1).ToString(), 11, AssistantFaint);
            key.HorizontalAlignment = HorizontalAlignment.Center;
            var tile = new Border
            {
                CornerRadius = new CornerRadius(12), Margin = new Thickness(6, 0, 6, 0), Background = lights[index] = new SolidColorBrush(Colors.Transparent),
                Child = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { portrait, name, key } }
            };
            tile.MouseLeftButtonDown += (_, e) =>
            {
                stage.Focus();
                Press(player);
                e.Handled = true;
            };
            AutomationProperties.SetName(tile, persona.Name);
            tiles[index] = tile;
            row.Children.Add(tile);
        }
        stage.Children.Add(row);

        start.Click += (_, _) => StartOrResume();
        void StartOrResume()
        {
            stage.Focus();
            if (paused && !game.Over)
            {
                var extend = game.Score >= game.Sequence.Count;
                if (!extend) game.Replay(); paused = false; _ = NextRoundAsync(extend);
            }
            else { game = new CopycatGame(); paused = false; _ = NextRoundAsync(); }
        }
        stage.KeyDown += (_, e) =>
        {
            var player = e.Key switch
            {
                >= Key.D1 and <= Key.D4 => e.Key - Key.D1,
                >= Key.NumPad1 and <= Key.NumPad4 => e.Key - Key.NumPad1,
                _ => -1
            };
            if (player >= 0)
            {
                Press(player);
                e.Handled = true;
            }
            else if (e.Key is Key.Space or Key.Enter && start.IsEnabled && e.OriginalSource == stage)
            {
                StartOrResume();
                e.Handled = true;
            }
        };
        stage.Unloaded += (_, _) => PauseCopycat();
        stage.IsVisibleChanged += (_, _) => { if (!stage.IsVisible) PauseCopycat(); };
        stage.IsHitTestVisibleChanged += (_, _) => { if (!stage.IsHitTestVisible) PauseCopycat(); };
        return stage;

        void Light(int player, bool on)
        {
            var version = ++lightVersions[player];
            var fromScale = faces[player].ScaleX; var fromColor = lights[player].Color;
            faces[player].BeginAnimation(ScaleTransform.ScaleXProperty, null); faces[player].BeginAnimation(ScaleTransform.ScaleYProperty, null); lights[player].BeginAnimation(SolidColorBrush.ColorProperty, null);
            var animate = stage.IsVisible && stage.IsHitTestVisible && SystemParameters.ClientAreaAnimation && !SystemParameters.HighContrast;
            var targetScale = on && animate ? 1.1 : 1;
            var tint = AssistantPersonas.All[player].Color; var targetColor = on ? Color.FromArgb(54, tint.R, tint.G, tint.B) : Colors.Transparent;
            faces[player].ScaleX = faces[player].ScaleY = targetScale; lights[player].Color = targetColor;
            if (!animate) return;
            var scale = new DoubleAnimation(fromScale, targetScale, TimeSpan.FromMilliseconds(110)) { FillBehavior = FillBehavior.Stop };
            scale.Completed += (_, _) =>
            {
                if (lightVersions[player] != version) return;
                faces[player].BeginAnimation(ScaleTransform.ScaleXProperty, null); faces[player].BeginAnimation(ScaleTransform.ScaleYProperty, null); lights[player].BeginAnimation(SolidColorBrush.ColorProperty, null);
            };
            faces[player].BeginAnimation(ScaleTransform.ScaleXProperty, scale);
            faces[player].BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(fromScale, targetScale, TimeSpan.FromMilliseconds(110)) { FillBehavior = FillBehavior.Stop });
            lights[player].BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(fromColor, targetColor, TimeSpan.FromMilliseconds(110)) { FillBehavior = FillBehavior.Stop });
        }

        void PauseCopycat()
        {
            paused = game.Sequence.Count > 0 && !game.Over;
            StopTurn(); listening = false; pressBusy = false; start.IsEnabled = true; start.Content = paused ? "Resume" : "Again";
            line.Text = paused ? "Paused. Resume to replay the round." : "Start when you are ready.";
            for (var index = 0; index < tiles.Length; index++) Light(index, false);
        }

        void StopTurn()
        {
            var previous = turn; turn = null;
            previous?.Cancel(); previous?.Dispose();
        }

        async Task NextRoundAsync(bool extend = true)
        {
            StopTurn();
            turn = new CancellationTokenSource();
            var token = turn.Token;
            listening = false;
            start.IsEnabled = false;
            if (extend) game.Extend();
            line.Text = game.Sequence.Count == 1 ? "Watch closely." : $"Round {game.Sequence.Count}. Watch.";
            try
            {
                await Task.Delay(450, token);
                var hold = Math.Max(170, 400 - game.Sequence.Count * 14);
                foreach (var player in game.Sequence)
                {
                    Light(player, true);
                    await Task.Delay(hold, token);
                    Light(player, false);
                    await Task.Delay(130, token);
                }
                listening = true;
                line.Text = "Your turn.";
            }
            catch (OperationCanceledException)
            {
                for (var index = 0; index < tiles.Length; index++)
                    Light(index, false);
            }
        }

        async void Press(int player)
        {
            if (!listening || pressBusy)
                return;
            pressBusy = true;
            var token = turn?.Token ?? CancellationToken.None;
            var step = game.Press(player);
            if (step is CopycatStep.Wrong or CopycatStep.RoundComplete) listening = false;
            var beaten = (step is CopycatStep.Wrong or CopycatStep.RoundComplete) && record(game.Score);
            Light(player, true);
            try { await Task.Delay(140, token); }
            catch (OperationCanceledException) { return; }
            finally { pressBusy = false; Light(player, false); }
            if (step == CopycatStep.Wrong)
            {
                listening = false;
                var who = AssistantPersonas.All[game.Sequence[Math.Min(game.Sequence.Count - 1, game.Score)]].Name;
                line.Text = (beaten ? "New best: " + Plural(game.Score, "round", "rounds") + ". " :
                    game.Score == 0 ? $"{who} is not impressed. " : $"{who} caught you after {Plural(game.Score, "round", "rounds")}. ") +
                    "Start again when you are ready.";
                start.Content = "Again";
                start.IsEnabled = true;
            }
            else if (step == CopycatStep.RoundComplete)
            {
                listening = false;
                line.Text = "Got it.";
                _ = NextRoundAsync();
            }
        }
    }

    private static SolidColorBrush PersonaWash(AssistantPersona persona)
    {
        var tint = persona.Color;
        var brush = new SolidColorBrush(Color.FromArgb(54, tint.R, tint.G, tint.B));
        brush.Freeze();
        return brush;
    }

    // Draws the whole field in one pass. A few hundred rectangles at most, and only when the game asks for a repaint.
    private sealed class SnakeBoard : FrameworkElement
    {
        private static readonly DependencyProperty StepProgressProperty = DependencyProperty.Register("StepProgress", typeof(double), typeof(SnakeBoard), new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsRender));
        private static readonly DependencyProperty BiteProgressProperty = DependencyProperty.Register("BiteProgress", typeof(double), typeof(SnakeBoard), new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsRender));
        private static readonly DependencyProperty EndProgressProperty = DependencyProperty.Register("EndProgress", typeof(double), typeof(SnakeBoard), new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsRender));
        private readonly Dictionary<DependencyProperty, int> clocks = [];
        private int nextClock;
        private (int X, int Y)[] previous = [];
        private (int X, int Y) eaten;
        private readonly Brush body;
        private readonly Brush food;
        private readonly Brush field;

        internal SnakeBoard(SnakeGame game, Brush body, Brush food, Brush field)
        {
            Game = game;
            this.body = body;
            this.food = food;
            this.field = field;
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
            Unloaded += (_, _) => StopMotion();
            IsVisibleChanged += (_, _) => { if (!IsVisible) StopMotion(); };
            IsHitTestVisibleChanged += (_, _) => { if (!IsHitTestVisible) StopMotion(); };
        }

        internal SnakeGame Game { get; set; }
        internal void PrepareStep() { previous = Game.Body.ToArray(); eaten = Game.Food; }
        internal void PresentStep(bool ate, bool ended)
        {
            if (!IsVisible || !IsHitTestVisible || !SystemParameters.ClientAreaAnimation || SystemParameters.HighContrast) { StopMotion(); return; }
            Animate(StepProgressProperty, Math.Min(130, Game.Interval * .9));
            if (ate) Animate(BiteProgressProperty, 330);
            if (ended) Animate(EndProgressProperty, 340);
        }
        private void Animate(DependencyProperty property, double milliseconds)
        {
            var version = ++nextClock; clocks[property] = version;
            var animation = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(milliseconds)) { FillBehavior = FillBehavior.Stop };
            animation.Completed += (_, _) => { if (clocks.GetValueOrDefault(property) == version) { BeginAnimation(property, null); clocks.Remove(property); } };
            BeginAnimation(property, animation, HandoffBehavior.SnapshotAndReplace);
        }
        private void StopMotion()
        {
            foreach (var property in new[] { StepProgressProperty, BiteProgressProperty, EndProgressProperty }) BeginAnimation(property, null);
            clocks.Clear(); previous = [];
        }

        protected override void OnRender(DrawingContext context)
        {
            var cell = Math.Floor(Math.Min((ActualWidth - 12) / SnakeGame.Columns, (ActualHeight - 12) / SnakeGame.Rows));
            if (cell < 4)
                return;
            var width = cell * SnakeGame.Columns;
            var height = cell * SnakeGame.Rows;
            var left = Math.Floor((ActualWidth - width) / 2);
            var top = Math.Floor((ActualHeight - height) / 2);
            var endProgress = (double)GetValue(EndProgressProperty);
            context.PushTransform(new TranslateTransform(Math.Sin(endProgress * Math.PI * 6) * (1 - endProgress) * 4, 0));
            context.DrawRoundedRectangle(field, null, new Rect(left - 6, top - 6, width + 12, height + 12), 10, 10);
            context.PushClip(new RectangleGeometry(new Rect(left, top, width, height), 5, 5));

            var crumb = Game.Food;
            var bite = (double)GetValue(BiteProgressProperty);
            context.DrawEllipse(food, null, new Point(left + (crumb.X + .5) * cell, top + (crumb.Y + .5) * cell), cell * .22 * (.7 + .3 * bite), cell * .22 * (.7 + .3 * bite));
            if (bite < 1)
                for (var bit = 0; bit < 7; bit++)
                {
                    var angle = bit * Math.PI * 2 / 7; var distance = bite * cell * 1.25;
                    context.PushOpacity(1 - bite); context.DrawEllipse(body, null, new Point(left + (eaten.X + .5) * cell + Math.Cos(angle) * distance, top + (eaten.Y + .5) * cell + Math.Sin(angle) * distance), cell * .08, cell * .08); context.Pop();
                }

            var head = true;
            var length = Game.Body.Count();
            var index = 0;
            foreach (var (x, y) in Game.Body)
            {
                var progress = (double)GetValue(StepProgressProperty);
                var old = previous.Length > 0 ? previous[Math.Min(index, previous.Length - 1)] : (x, y);
                var dx = x - old.Item1; if (Math.Abs(dx) > SnakeGame.Columns / 2) dx += dx < 0 ? SnakeGame.Columns : -SnakeGame.Columns;
                var dy = y - old.Item2; if (Math.Abs(dy) > SnakeGame.Rows / 2) dy += dy < 0 ? SnakeGame.Rows : -SnakeGame.Rows;
                var shownX = (old.Item1 + dx * progress + SnakeGame.Columns) % SnakeGame.Columns;
                var shownY = (old.Item2 + dy * progress + SnakeGame.Rows) % SnakeGame.Rows;
                var spot = new Rect(left + shownX * cell + 1, top + shownY * cell + 1, cell - 2, cell - 2);
                if (head)
                {
                    // The head is the coding-chat cat, so the snake is really a cat with a very long tail.
                    var face = AgentArt.Face(Game.Over ? AgentState.Failed : AgentState.Working);
                    var grown = new Rect(spot.X - cell * .18, spot.Y - cell * .02, cell * 1.36 - 2, cell * 1.02 - 2);
                    context.DrawImage(face, grown);
                    head = false;
                }
                else
                {
                    context.PushOpacity(1 - .55 * index / Math.Max(1, length));
                    context.DrawRoundedRectangle(body, null, spot, 4, 4);
                    context.Pop();
                }
                index++;
            }
            context.Pop(); context.Pop();
        }
    }
}
