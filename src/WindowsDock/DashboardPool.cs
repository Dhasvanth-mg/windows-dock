using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WindowsDock;

public partial class DashboardWindow
{
    private sealed record PoolPreferences(int Mode = 1, PoolDifficulty Difficulty = PoolDifficulty.Normal, bool Guide = true,
        bool Motion = true, double Power = .5, bool Expanded = true);
    private PoolPreferences? poolPreferences;
    private PoolGame? poolGame;
    private double poolAngle;
    private void ShowPool() { playGame = 3; ShowDockDashboard(); ShowPage(DashboardPage.Play); }
    private FrameworkElement PoolStage()
    {
        poolPreferences ??= DockData.Read<PoolPreferences>("pool-options.json") ?? new();
        var options = poolPreferences with { Mode = Math.Clamp(poolPreferences.Mode, 0, 2), Power = double.IsFinite(poolPreferences.Power) ? Math.Clamp(poolPreferences.Power, .05, 1) : .5 };
        var mode = options.Mode;
        var thinking = false;
        Button shoot = null!, newRack = null!;
        poolGame ??= Load(mode);
        var root = new DockPanel { LastChildFill = true };
        var top = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        var status = Text("", 12, AssistantInk, true); status.TextWrapping = TextWrapping.Wrap;
        var groups = Text("", 11, AssistantSecondary); groups.TextWrapping = TextWrapping.Wrap;
        var power = Text("", 12, AssistantInk, true);
        var powerSlider = new Slider { Minimum = 5, Maximum = 100, Value = options.Power * 100, Width = 138, VerticalAlignment = VerticalAlignment.Center,
            SmallChange = 4, LargeChange = 10, Margin = new Thickness(10, 0, 8, 0) };
        AutomationProperties.SetName(powerSlider, "Pool shot strength");
        var difficulty = new ComboBox { ItemsSource = new[] { "Easy", "Normal", "Hard" }, SelectedIndex = Math.Clamp((int)options.Difficulty, 0, 2), MinWidth = 86, Margin = new Thickness(8, 0, 0, 0) };
        AutomationProperties.SetName(difficulty, "Pool computer difficulty");
        var guide = Switch("Pool projection guide", options.Guide); guide.Margin = new Thickness(12, 0, 5, 0);
        var motion = Switch("Pool animations", options.Motion); motion.Margin = new Thickness(10, 0, 5, 0);
        var scene = new PoolTableVisual(() => poolGame!, CanPlay) { Power = options.Power, Angle = poolAngle, ShowGuide = options.Guide, Motion = options.Motion };
        var picture = new Viewbox { Child = scene, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, MaxHeight = 480 };
        shoot = ActionButton("Shoot", Shoot); MarkPrimary(shoot, true);
        newRack = ActionButton("New rack", async () => await NewRack());
        var expand = IconButton(0xE740, "Expand pool");
        var normalSize = new Size(Width, Height); var expanded = false; var loadedSize = false;
        CancellationTokenSource? computerTurn = null;
        var powerSave = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
        powerSave.Tick += (_, _) => { powerSave.Stop(); SaveOptions(); };
        top.Children.Add(Segmented("Pool mode", ["Practice", "Computer", "Two players"], mode, ChangeMode));
        top.Children.Add(difficulty); top.Children.Add(guide); top.Children.Add(Text("Guide", 11, AssistantSecondary));
        top.Children.Add(motion); top.Children.Add(Text("Animate", 11, AssistantSecondary));
        newRack.Margin = new Thickness(12, 0, 8, 0); top.Children.Add(newRack); top.Children.Add(expand);
        DockPanel.SetDock(top, Dock.Top); root.Children.Add(top);
        var headings = new StackPanel { Margin = new Thickness(0, 0, 0, 7), Children = { status, groups } };
        DockPanel.SetDock(headings, Dock.Top); root.Children.Add(headings);
        var footer = new DockPanel { Margin = new Thickness(0, 7, 0, 0) };
        var controls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        controls.Children.Add(power); controls.Children.Add(powerSlider); controls.Children.Add(shoot); DockPanel.SetDock(controls, Dock.Right); footer.Children.Add(controls);
        var instructions = Text("Aim with the mouse · wheel sets power · click or Space shoots · arrows adjust aim/power · G toggles guide", 11, AssistantSecondary);
        instructions.TextWrapping = TextWrapping.Wrap; instructions.VerticalAlignment = VerticalAlignment.Center; footer.Children.Add(instructions);
        DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer); root.Children.Add(picture);
        scene.AimChanged += value => { poolAngle = value; scene.Angle = value; };
        scene.PowerChanged += delta => powerSlider.Value = Math.Clamp(powerSlider.Value + delta / 120d * 4, 5, 100);
        scene.PlaceRequested += point => { if (CanPlay() && poolGame!.PlaceCue(point)) { SaveGame(); Update(); } };
        scene.ShootRequested += Shoot;
        scene.ShotFinished += Finished;
        scene.KeyPressed += key =>
        {
            if (key == Key.G) { guide.IsChecked = !guide.IsChecked; ApplyGuide(); return; }
            if (key == Key.R) { _ = NewRack(); return; }
            if (!CanPlay()) return;
            if (key is Key.Up or Key.Add) powerSlider.Value += 4;
            else if (key is Key.Down or Key.Subtract) powerSlider.Value -= 4;
            else if (key is Key.Left or Key.Right) { poolAngle += (key == Key.Left ? -1 : 1) * Math.PI / 90; scene.Angle = poolAngle; }
            else if (key is Key.Space or Key.Enter)
            {
                if (poolGame!.State.BallInHand) { poolGame.PlaceCue(poolGame.Cue.Position); SaveGame(); Update(); }
                else Shoot();
            }
        };
        powerSlider.ValueChanged += (_, _) =>
        {
            options = options with { Power = powerSlider.Value / 100 }; scene.Power = options.Power; power.Text = $"Power {powerSlider.Value:0}%";
            powerSave.Stop(); powerSave.Start();
        };
        guide.Click += (_, _) => ApplyGuide();
        motion.Click += (_, _) => { options = options with { Motion = motion.IsChecked == true }; scene.Motion = options.Motion; SaveOptions(); scene.Refresh(); };
        difficulty.SelectionChanged += (_, _) => { options = options with { Difficulty = (PoolDifficulty)Math.Max(0, difficulty.SelectedIndex) }; SaveOptions(); };
        expand.Click += (_, _) => SetExpanded(!expanded, true);
        root.PreviewKeyDown += (_, args) => { if (args.Key == Key.F11) { SetExpanded(!expanded, true); args.Handled = true; } };
        root.Loaded += (_, _) =>
        {
            if (!loadedSize) { normalSize = new Size(Width, Height); loadedSize = true; }
            SetExpanded(options.Expanded, false); Update(); ScheduleComputer();
        };
        root.IsVisibleChanged += (_, _) => { if (!root.IsVisible) Pause(); else { Update(); ScheduleComputer(); } };
        root.IsHitTestVisibleChanged += (_, _) => { if (!root.IsHitTestVisible) Pause(); else if (root.IsVisible) ScheduleComputer(); };
        root.Unloaded += (_, _) => { Pause(); powerSave.Stop(); SaveOptions(); if (expanded) { Width = normalSize.Width; Height = normalSize.Height; expanded = false; } };
        Update(); return root;

        bool CanPlay() => poolGame != null && !thinking && !poolGame.State.Moving && poolGame.State.Winner == null && (mode != 1 || poolGame.State.Player == 0);
        PoolGame Load(int value)
        {
            var saved = DockData.Read<PoolState>("pool-" + value + ".json");
            return PoolGame.Valid(saved) ? new PoolGame(saved!) : new PoolGame(value == 0);
        }
        void SaveGame()
        {
            try { DockData.Save("pool-" + mode + ".json", poolGame!.Snapshot()); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { status.Text = "The table could not be saved."; }
        }
        void SaveOptions()
        {
            poolPreferences = options;
            try { DockData.Save("pool-options.json", options); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
        void ApplyGuide() { options = options with { Guide = guide.IsChecked == true }; scene.ShowGuide = options.Guide; scene.Refresh(); SaveOptions(); }
        void ChangeMode(int value)
        {
            if (value == mode) return;
            Pause(); SaveGame(); mode = value; options = options with { Mode = value }; poolGame = Load(value); thinking = false;
            scene.ResetPresentation(); SaveOptions(); Update(); ScheduleComputer(); scene.Focus();
        }
        void Update()
        {
            var state = poolGame!.State;
            string Player(int value) => mode == 1 ? value == 0 ? "You" : "Computer" : "Player " + (value + 1);
            status.Text = thinking ? "Computer is lining up a shot…" : state.Moving ? Player(state.Player) + " · balls in motion"
                : state.Winner is { } winner && mode == 1 ? winner == 0 ? "You win." : "Computer wins."
                : state.Message.Replace("Player 1", Player(0), StringComparison.Ordinal).Replace("Player 2", Player(1), StringComparison.Ordinal);
            var target = state.SolidsPlayer == null ? "Open table" : poolGame.Remaining(state.Player) == 0 ? "On the 8 ball" : poolGame.Own(1, state.Player) ? "Solids" : "Stripes";
            groups.Text = mode == 0 ? $"Practice · {state.Balls.Count(ball => ball.Id > 0 && ball.Pocketed)}/15 potted · {state.ShotNumber} shots"
                : Player(state.Player) + " · " + target + "  |  " + (state.SolidsPlayer is { } solids ? Player(solids) + ": solids · " + Player(1 - solids) + ": stripes" : "Pot a colour to claim your group") + "  |  Pot your group, then the 8. Fouls give ball in hand.";
            power.Text = $"Power {options.Power * 100:0}%"; shoot.IsEnabled = CanPlay() && !state.BallInHand;
            newRack.IsEnabled = !state.Moving && !thinking; difficulty.Visibility = mode == 1 ? Visibility.Visible : Visibility.Collapsed;
            scene.Refresh();
        }
        void Shoot()
        {
            if (!CanPlay()) return;
            var origin = poolGame!.Cue.Position;
            if (!poolGame.Shoot(poolAngle, options.Power)) return;
            SaveGame(); scene.Strike(origin, poolAngle); Update();
        }
        void Finished()
        {
            SaveGame(); Update(); if (poolGame!.State.Winner != null) scene.Celebrate(); else ScheduleComputer();
        }
        async Task NewRack()
        {
            if (poolGame!.State.Moving || thinking) return;
            if (poolGame.State.ShotNumber > 0 && poolGame.State.Winner == null && !await ConfirmAsync(this, "Start a new pool rack? The current table will be replaced.", "New rack", false)) return;
            poolGame = new PoolGame(mode == 0); poolAngle = 0; scene.Angle = 0; scene.ResetPresentation(); SaveGame(); Update(); scene.Focus();
        }
        void Pause()
        {
            computerTurn?.Cancel(); computerTurn?.Dispose(); computerTurn = null; thinking = false;
            if (poolGame!.State.Moving) poolGame.Settle(); SaveGame();
        }
        async void ScheduleComputer()
        {
            if (mode != 1 || poolGame!.State.Player != 1 || poolGame.State.Moving || poolGame.State.Winner != null || thinking || !root.IsVisible || !root.IsHitTestVisible) return;
            computerTurn?.Cancel(); computerTurn?.Dispose(); computerTurn = new CancellationTokenSource(); var token = computerTurn.Token;
            thinking = true; Update();
            try
            {
                await Task.Delay(580, token);
                if (token.IsCancellationRequested || mode != 1 || !root.IsVisible || !root.IsHitTestVisible) return;
                var shot = poolGame.ComputerShot(options.Difficulty); thinking = false; var origin = poolGame.Cue.Position;
                if (poolGame.Shoot(shot.Angle, shot.Power)) { SaveGame(); scene.Strike(origin, shot.Angle); Update(); }
                else { status.Text = "Computer could not take this shot. Start a new rack."; }
            }
            catch (OperationCanceledException) { }
            finally { if (!token.IsCancellationRequested) thinking = false; }
        }
        void SetExpanded(bool value, bool save)
        {
            expanded = value; options = options with { Expanded = value };
            if (value) { Width = Math.Min(1120, TaskbarScreen().WorkingArea.Width / VisualTreeHelper.GetDpi(this).DpiScaleX - 24); Height = Math.Min(780, MaxHeight); picture.MaxHeight = 480; }
            else { Width = normalSize.Width; Height = normalSize.Height; picture.MaxHeight = 255; }
            AutomationProperties.SetName(expand, value ? "Compact pool" : "Expand pool"); expand.ToolTip = value ? "Compact pool" : "Expand pool";
            if (save) SaveOptions();
        }
    }

    private static bool PoolOwnsWheel(DependencyObject target)
    {
        for (DependencyObject? item = target; item != null; item = item is Visual visual ? VisualTreeHelper.GetParent(visual) : LogicalTreeHelper.GetParent(item))
            if (item is PoolTableVisual or ClassicCanvas) return true;
        return false;
    }
}
