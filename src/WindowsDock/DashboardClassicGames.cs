using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace WindowsDock;

public partial class DashboardWindow
{
    private sealed record ClassicOptions(int Mode = 0, int Level = 1, int Human = 1, bool Flipped = false);
    private sealed record ClassicView(bool Expanded = true);
    private sealed record MinesOptions(int Difficulty = 0, int[]? Best = null);
    private MinesGame? minesGame;
    private SolitaireGame? solitaireGame;
    private ChessGame? chessGame;
    private ReversiGame? reversiGame;

    private static void SaveClassic<T>(string file, T data)
    {
        try { DockData.Save(file, data); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { DockLog.Write("games", "The game could not be saved.", error); }
    }
    private DockPanel ClassicStage(string name, WrapPanel toolbar, TextBlock status, FrameworkElement content, TextBlock footer)
    {
        var root = new DockPanel { LastChildFill = true }; var options = DockData.Read<ClassicView>(name + "-view.json") ?? new();
        var normal = new Size(Width, Height); var expanded = false; var expand = IconButton(0xE740, "Expand " + name);
        foreach (var button in toolbar.Children.OfType<Button>()) button.Margin = new Thickness(button.Margin.Left, button.Margin.Top, button.Margin.Right + 6, button.Margin.Bottom);
        expand.Margin = new Thickness(12, 0, 0, 0); toolbar.Children.Add(expand);
        toolbar.Margin = new Thickness(0, 0, 0, 8); DockPanel.SetDock(toolbar, Dock.Top); root.Children.Add(toolbar);
        status.TextWrapping = TextWrapping.Wrap; status.Margin = new Thickness(0, 0, 0, 8); DockPanel.SetDock(status, Dock.Top); root.Children.Add(status);
        footer.TextWrapping = TextWrapping.Wrap; footer.Margin = new Thickness(0, 8, 0, 0); DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer); root.Children.Add(content);
        root.Loaded += (_, _) => { if (!expanded) normal = new Size(Width, Height); Resize(options.Expanded); };
        root.Unloaded += (_, _) => { if (expanded) { Width = normal.Width; Height = normal.Height; expanded = false; } };
        expand.Click += (_, _) => Toggle();
        root.PreviewKeyDown += (_, args) => { if (args.Key == Key.F11) { Toggle(); args.Handled = true; } };
        return root;
        void Toggle() { options = options with { Expanded = !expanded }; Resize(options.Expanded); SaveClassic(name + "-view.json", options); }
        void Resize(bool value)
        {
            expanded = value;
            if (value) { Width = Math.Min(1120, TaskbarScreen().WorkingArea.Width / VisualTreeHelper.GetDpi(this).DpiScaleX - 24); Height = Math.Min(780, MaxHeight); }
            else { Width = normal.Width; Height = normal.Height; }
            var label = (value ? "Compact " : "Expand ") + name; AutomationProperties.SetName(expand, label); expand.ToolTip = label;
        }
    }
    private static Viewbox GamePicture(FrameworkElement scene) => new() { Child = scene, MaxHeight = 520, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center };
    private static Grid BoardAndDetails(FrameworkElement board, FrameworkElement detail)
    {
        var grid = new Grid(); grid.ColumnDefinitions.Add(new ColumnDefinition()); grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
        var picture = GamePicture(board); grid.Children.Add(picture); detail.Margin = new Thickness(20, 16, 0, 0); Grid.SetColumn(detail, 1); grid.Children.Add(detail);
        grid.SizeChanged += (_, _) => { var show = grid.ActualWidth >= 720; detail.Visibility = show ? Visibility.Visible : Visibility.Collapsed; grid.ColumnDefinitions[1].Width = new GridLength(show ? 190 : 0); };
        return grid;
    }

    private FrameworkElement MinesStage()
    {
        var options = DockData.Read<MinesOptions>("mines-options.json") ?? new(); var level = Math.Clamp(options.Difficulty, 0, 2);
        var best = options.Best is { Length: 3 } ? options.Best.ToArray() : new int[3];
        minesGame ??= Load(level); var game = minesGame;
        var board = new ClassicBoardVisual(() => game); var toolbar = new WrapPanel(); var status = Text("", 13, AssistantInk, true);
        var footer = Text("Click reveals · right-click or F flags · click a numbered tile to clear its neighbours · arrows and Space also work", 11, AssistantSecondary);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; var difficulty = new ComboBox { ItemsSource = new[] { "Beginner · 9 × 9", "Intermediate · 16 × 16", "Expert · 30 × 16" }, SelectedIndex = level, MinWidth = 168, Margin = new Thickness(0, 0, 12, 0) };
        DockPanel root = null!;
        AutomationProperties.SetName(difficulty, "Minesweeper difficulty"); toolbar.Children.Add(difficulty);
        toolbar.Children.Add(ActionButton("New field", () => { Pause(); minesGame = game = new MinesGame(level); board.CursorCell = 0; board.UpdateSize(); Save(); Update(); board.Focus(); }));
        var flagMode = Switch("Flag mode"); flagMode.Margin = new Thickness(14, 0, 5, 0); toolbar.Children.Add(flagMode); toolbar.Children.Add(Text("Flag mode", 12, AssistantSecondary));
        root = ClassicStage("minesweeper", toolbar, status, GamePicture(board), footer);
        board.Activated += (at, flag) =>
        {
            var won = game.State.Won; var changed = flag || flagMode.IsChecked == true ? game.Flag(at) : game.Reveal(at);
            if (!changed) return;
            if (!won && game.State.Won && (best[level] == 0 || game.State.Seconds < best[level])) { best[level] = Math.Max(1, game.State.Seconds); SaveClassic("mines-options.json", new MinesOptions(level, best)); }
            Save(); Update(); board.AnimateChange();
        };
        timer.Tick += (_, _) => { game.State.Seconds = Math.Min(604800, game.State.Seconds + 1); Update(); if (game.State.Seconds % 15 == 0) Save(); };
        difficulty.SelectionChanged += (_, _) =>
        {
            Pause(); level = Math.Clamp(difficulty.SelectedIndex, 0, 2); minesGame = game = Load(level); board.CursorCell = 0; board.UpdateSize();
            SaveClassic("mines-options.json", new MinesOptions(level, best)); Update();
        };
        root.Loaded += (_, _) => { Update(); board.Focus(); };
        root.IsVisibleChanged += (_, _) => { if (!root.IsVisible) Pause(); else Update(); };
        root.IsHitTestVisibleChanged += (_, _) => { if (!root.IsHitTestVisible) Pause(); else Update(); };
        root.Unloaded += (_, _) => Pause(); Update(); return root;
        MinesGame Load(int value) { var saved = DockData.Read<MinesState>("mines-" + value + ".json"); return MinesGame.Valid(saved) ? new MinesGame(saved!) : new MinesGame(value); }
        void Save() => SaveClassic("mines-" + level + ".json", game.State.Copy());
        void Pause() { timer.Stop(); Save(); }
        void Update()
        {
            var remaining = game.State.MineCount - game.State.Flags.Count(flag => flag); var seconds = game.State.Seconds;
            status.Text = (game.State.Won ? "Field cleared" : game.State.Lost ? "Mine hit. Start a new field to try again" : !game.State.Started ? "Your first reveal is safe" : "Clear every safe tile") + $"  ·  {remaining} mines  ·  {seconds / 60:0}:{seconds % 60:00}" + (best[level] > 0 ? $"  ·  Best {best[level] / 60:0}:{best[level] % 60:00}" : "");
            if (root.IsLoaded && root.IsVisible && root.IsHitTestVisible && game.State.Started && !game.Ended) timer.Start(); else timer.Stop();
            board.InvalidateVisual();
        }
    }

    private FrameworkElement SolitaireStage()
    {
        var draw = DockData.Read<int?>("solitaire-draw.json") == 3 ? 3 : 1;
        solitaireGame ??= Load(draw); var game = solitaireGame; draw = game.State.Draw;
        var scene = new SolitaireTableVisual(() => game); var toolbar = new WrapPanel(); var status = Text("", 13, AssistantInk, true);
        const string instructions = "Click a card or stack, then its destination · drag to move · double-click or right-click a top card for its foundation · D draws · H hints · Ctrl+Z undoes";
        var footer = Text(instructions, 11, AssistantSecondary);
        Button undo = null!, finish = null!, drawButton = null!;
        toolbar.Children.Add(Segmented("Solitaire draw", ["Draw one", "Draw three"], draw == 3 ? 1 : 0, index => { Save(); draw = index == 1 ? 3 : 1; solitaireGame = game = Load(draw); SaveClassic("solitaire-draw.json", draw); scene.AfterChange(); Update(); }));
        drawButton = ActionButton("Draw cards", () => Change(() => game.Draw())); drawButton.Margin = new Thickness(12, 0, 0, 0); toolbar.Children.Add(drawButton);
        undo = ActionButton("Undo", () => Change(() => game.Undo())); toolbar.Children.Add(undo); toolbar.Children.Add(ActionButton("Hint", Hint));
        finish = ActionButton("Auto-finish", () => Change(() => game.Finish())); toolbar.Children.Add(finish);
        toolbar.Children.Add(ActionButton("New deal", () => { solitaireGame = game = new SolitaireGame(draw); Save(); footer.Text = instructions; scene.AfterChange(); Update(); scene.Focus(); }));
        var scroll = new Viewbox { Child = scene, Stretch = Stretch.Uniform };
        var root = ClassicStage("solitaire", toolbar, status, scroll, footer);
        scene.DrawRequested += () => Change(() => game.Draw()); scene.MoveRequested += (from, to) => Change(() => game.Move(from, to)); scene.FoundationRequested += from => Change(() => game.ToFoundation(from)); scene.HintRequested += Hint;
        root.PreviewKeyDown += (_, args) => { if (args.Key == Key.Z && Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) { Change(() => game.Undo()); args.Handled = true; } };
        root.Unloaded += (_, _) => Save(); root.IsVisibleChanged += (_, _) => { if (!root.IsVisible) Save(); };
        root.Loaded += (_, _) => scene.Focus(); Update(); return root;
        SolitaireGame Load(int count) { var saved = DockData.Read<SolitaireSave>("solitaire-" + count + ".json"); return saved != null && SolitaireGame.Valid(saved.Current) ? new SolitaireGame(saved) : new SolitaireGame(count); }
        void Save() => SaveClassic("solitaire-" + draw + ".json", game.Snapshot());
        void Change(Func<bool> action) { scene.BeforeChange(); if (!action()) return; Save(); footer.Text = instructions; scene.AfterChange(); Update(); }
        void Hint() { scene.Hint = game.Hint(); scene.Selected = null; footer.Text = scene.Hint?.Text ?? "No forward move is available. Undo or start a new deal."; scene.InvalidateVisual(); }
        void Update() { status.Text = game.State.Won ? "All four foundations complete. Table cleared." : $"Klondike · {game.State.Moves} moves · {game.State.Foundations.Sum(pile => pile.Count)}/52 in foundations"; undo.IsEnabled = game.History.Count > 0; finish.IsEnabled = game.CanFinish; drawButton.IsEnabled = !game.State.Won && (game.State.Stock.Count > 0 || game.State.Waste.Count > 0); }
    }

    private FrameworkElement ChessStage()
    {
        var options = DockData.Read<ClassicOptions>("chess-options.json") ?? new(); options = options with { Mode = Math.Clamp(options.Mode, 0, 1), Level = Math.Clamp(options.Level, 0, 2), Human = options.Human == -1 ? -1 : 1 };
        var saved = DockData.Read<ChessSave>("chess.json"); chessGame ??= saved != null && ChessRules.Valid(saved.Current) ? new ChessGame(saved) : new ChessGame(); var game = chessGame;
        const string instructions = "Select a piece, then a marked square · arrows and Enter also work · Ctrl+Z takes back · F11 expands";
        var board = new ClassicBoardVisual(() => game) { Flipped = options.Flipped }; var toolbar = new WrapPanel(); var status = Text("", 13, AssistantInk, true); var footer = Text(instructions, 11, AssistantSecondary);
        var detail = new StackPanel(); detail.Children.Add(Text("Moves", 14, AssistantInk, true)); var movesText = Text("", 13, AssistantSecondary); movesText.TextWrapping = TextWrapping.Wrap; movesText.Margin = new Thickness(0, 12, 0, 0); detail.Children.Add(movesText);
        var promotion = new WrapPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(8, 0, 0, 0) }; ChessMove[] pending = [];
        CancellationTokenSource? job = null; var busy = false; Button undo = null!, hint = null!, resign = null!, claim = null!; ComboBox difficulty = null!, colour = null!; DockPanel root = null!;
        toolbar.Children.Add(Segmented("Chess mode", ["Computer", "Two players"], options.Mode, value => { Cancel(); options = options with { Mode = value }; SaveOptions(); Update(); Schedule(); }));
        difficulty = new ComboBox { ItemsSource = new[] { "Easy", "Normal", "Hard" }, SelectedIndex = options.Level, MinWidth = 82, Margin = new Thickness(8, 0, 0, 0) }; AutomationProperties.SetName(difficulty, "Chess difficulty"); toolbar.Children.Add(difficulty);
        colour = new ComboBox { ItemsSource = new[] { "Play as white", "Play as black" }, SelectedIndex = options.Human == 1 ? 0 : 1, MinWidth = 122, Margin = new Thickness(8, 0, 8, 0) }; AutomationProperties.SetName(colour, "Chess side"); toolbar.Children.Add(colour);
        undo = ActionButton("Take back", Undo); toolbar.Children.Add(undo); hint = ActionButton("Hint", () => Schedule(true)); toolbar.Children.Add(hint);
        toolbar.Children.Add(ActionButton("Flip board", () => { options = options with { Flipped = !options.Flipped }; board.Flipped = options.Flipped; board.InvalidateVisual(); SaveOptions(); }));
        toolbar.Children.Add(ActionButton("New game", () => { Cancel(); chessGame = game = new ChessGame(); ClearSelection(); Save(); Update(); Schedule(); }));
        resign = ActionButton("Resign", () => { if (!CanPlay()) return; Cancel(); game.Resign(); ClearSelection(); Save(); Update(); }); toolbar.Children.Add(resign);
        claim = ActionButton("Claim draw", () => { if (!CanPlay() || !game.ClaimDraw()) return; Save(); Update(); }); toolbar.Children.Add(claim);
        toolbar.Children.Add(promotion);
        root = ClassicStage("chess", toolbar, status, BoardAndDetails(board, detail), footer);
        foreach (var piece in new[] { ("Queen", 5), ("Rook", 4), ("Bishop", 3), ("Knight", 2) })
        { var choice = piece.Item2; promotion.Children.Add(ActionButton(piece.Item1, () => { if (pending.FirstOrDefault(move => move.Promotion == choice) is var move && move.Promotion != 0) Play(move); })); }
        board.Activated += (at, right) =>
        {
            if (!CanPlay()) return;
            if (right) { ClearSelection(); return; }
            var legal = ChessRules.Legal(game.Position); var choices = legal.Where(move => move.From == board.Selected && move.To == at).ToArray();
            if (choices.Length == 1) { Play(choices[0]); return; }
            if (choices.Length > 1) { pending = choices; promotion.Visibility = Visibility.Visible; footer.Text = "Promote to Queen, Rook, Bishop or Knight. Choose above."; Update(); return; }
            pending = []; promotion.Visibility = Visibility.Collapsed; board.Selected = game.Position.Board[at] * (game.Position.White ? 1 : -1) > 0 ? at : -1;
            board.Targets = legal.Where(move => move.From == board.Selected).Select(move => move.To).ToHashSet(); board.InvalidateVisual();
        };
        difficulty.SelectionChanged += (_, _) => { Cancel(); options = options with { Level = Math.Clamp(difficulty.SelectedIndex, 0, 2) }; SaveOptions(); Update(); Schedule(); };
        colour.SelectionChanged += (_, _) => { Cancel(); options = options with { Human = colour.SelectedIndex == 0 ? 1 : -1, Flipped = colour.SelectedIndex == 1 }; board.Flipped = options.Flipped; ClearSelection(); SaveOptions(); Update(); Schedule(); };
        root.Loaded += (_, _) => { Update(); Schedule(); board.Focus(); };
        root.IsVisibleChanged += (_, _) => { if (!root.IsVisible) { Cancel(); Save(); } else { Update(); Schedule(); } };
        root.IsHitTestVisibleChanged += (_, _) => { if (!root.IsHitTestVisible) Cancel(); else { Update(); Schedule(); } };
        root.Unloaded += (_, _) => { Cancel(); Save(); };
        root.PreviewKeyDown += (_, args) => { if (args.Key == Key.Z && Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) { Undo(); args.Handled = true; } };
        Update(); return root;
        bool CanPlay() => !busy && game.Result == null && (options.Mode == 1 || game.Position.White == (options.Human == 1));
        void Save() => SaveClassic("chess.json", game.Snapshot());
        void SaveOptions() => SaveClassic("chess-options.json", options);
        void ClearSelection() { board.Selected = -1; board.Targets.Clear(); pending = []; promotion.Visibility = Visibility.Collapsed; board.InvalidateVisual(); }
        void Play(ChessMove move) { var before = game.Position.Copy(); if (!game.Play(move)) return; ClearSelection(); footer.Text = instructions; board.Moved(before); Save(); Update(); Schedule(); }
        void Undo() { Cancel(); if (!game.Undo()) return; while (options.Mode == 0 && game.Position.White != (options.Human == 1) && game.History.Count > 0) game.Undo(); ClearSelection(); Save(); Update(); Schedule(); }
        void Cancel() { var old = job; job = null; old?.Cancel(); old?.Dispose(); busy = false; }
        void Update()
        {
            status.Text = busy ? "Computer is thinking…" : pending.Length > 0 ? "Choose a promotion piece." : game.Result ?? (game.Position.White ? "White" : "Black") + " to move" + (ChessRules.InCheck(game.Position, game.Position.White) ? " · Check" : "");
            var positions = game.History.Skip(1).Append(game.Position).TakeLast(18).ToArray(); movesText.Text = positions.Length == 0 ? "Your moves appear here." : string.Join("\n", positions.Select(position => (position.White ? position.Fullmove - 1 + "… " : position.Fullmove + ". ") + position.LastMove));
            undo.IsEnabled = game.History.Count > 0; hint.IsEnabled = CanPlay(); resign.IsEnabled = CanPlay(); claim.Visibility = game.CanClaimDraw ? Visibility.Visible : Visibility.Collapsed; claim.IsEnabled = CanPlay(); difficulty.Visibility = colour.Visibility = options.Mode == 0 ? Visibility.Visible : Visibility.Collapsed; board.InvalidateVisual();
        }
        async void Schedule(bool hintOnly = false)
        {
            if (root == null || !root.IsLoaded || !root.IsVisible || !root.IsHitTestVisible || busy || game.Result != null || !hintOnly && (options.Mode != 0 || game.Position.White == (options.Human == 1))) return;
            if (!hintOnly && game.ClaimDraw()) { Save(); Update(); return; }
            Cancel(); job = new CancellationTokenSource(); var token = job.Token; var match = game; var position = game.Position.Copy(); var level = options.Level; busy = true; Update();
            try
            {
                if (!hintOnly) await Task.Delay(320, token);
                var move = await Task.Run(() => ChessRules.Computer(position, hintOnly ? 1 : level, token), token);
                if (token.IsCancellationRequested || !ReferenceEquals(match, game) || !root.IsVisible || !root.IsHitTestVisible) return;
                busy = false;
                if (move is { } chosen)
                {
                    if (hintOnly) { ClearSelection(); board.Selected = chosen.From; board.Targets.Add(chosen.To); footer.Text = "Hint: " + ChessRules.Notation(position, chosen, ChessRules.Legal(position)) + ". Select the marked square to play it."; board.InvalidateVisual(); }
                    else Play(chosen);
                }
                Update();
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { if (!token.IsCancellationRequested) { busy = false; status.Text = "The computer could not finish. Try Hint or a new game."; DockLog.Write("games", "Chess search failed.", error); } }
        }
    }

    private FrameworkElement ReversiStage()
    {
        var options = DockData.Read<ClassicOptions>("reversi-options.json") ?? new(); options = options with { Mode = Math.Clamp(options.Mode, 0, 1), Level = Math.Clamp(options.Level, 0, 2), Human = options.Human == -1 ? -1 : 1 };
        var saved = DockData.Read<ReversiSave>("reversi.json"); reversiGame ??= saved != null && ReversiGame.Valid(saved.Current) ? new ReversiGame(saved) : new ReversiGame(); var game = reversiGame;
        var board = new ClassicBoardVisual(() => game); var toolbar = new WrapPanel(); var status = Text("", 13, AssistantInk, true); var footer = Text("Place a disc to bracket an opposing line · dots show legal moves · Black starts · a player with no legal move passes automatically", 11, AssistantSecondary);
        var detail = new StackPanel(); detail.Children.Add(Text("Reversi", 18, AssistantInk, true)); var score = Text("", 15, AssistantInk); score.Margin = new Thickness(0, 14, 0, 12); detail.Children.Add(score); var rules = Text("Keep the corners. The player with more discs wins when neither player can move.", 13, AssistantSecondary); rules.TextWrapping = TextWrapping.Wrap; detail.Children.Add(rules);
        CancellationTokenSource? job = null; var busy = false; DockPanel root = null!; Button undo = null!, hint = null!; ComboBox difficulty = null!, colour = null!;
        toolbar.Children.Add(Segmented("Reversi mode", ["Computer", "Two players"], options.Mode, value => { Cancel(); options = options with { Mode = value }; SaveOptions(); Update(); Schedule(); }));
        difficulty = new ComboBox { ItemsSource = new[] { "Easy", "Normal", "Hard" }, SelectedIndex = options.Level, MinWidth = 82, Margin = new Thickness(8, 0, 0, 0) }; AutomationProperties.SetName(difficulty, "Reversi difficulty"); toolbar.Children.Add(difficulty);
        colour = new ComboBox { ItemsSource = new[] { "Play as black", "Play as white" }, SelectedIndex = options.Human == 1 ? 0 : 1, MinWidth = 122, Margin = new Thickness(8, 0, 8, 0) }; AutomationProperties.SetName(colour, "Reversi side"); toolbar.Children.Add(colour);
        undo = ActionButton("Take back", Undo); toolbar.Children.Add(undo); hint = ActionButton("Hint", () => Schedule(true)); toolbar.Children.Add(hint);
        toolbar.Children.Add(ActionButton("New game", () => { Cancel(); reversiGame = game = new ReversiGame(); Save(); Update(); Schedule(); }));
        root = ClassicStage("reversi", toolbar, status, BoardAndDetails(board, detail), footer);
        board.Activated += (at, right) => { if (right || !CanPlay()) return; Play(at); };
        difficulty.SelectionChanged += (_, _) => { Cancel(); options = options with { Level = Math.Clamp(difficulty.SelectedIndex, 0, 2) }; SaveOptions(); Update(); Schedule(); };
        colour.SelectionChanged += (_, _) => { Cancel(); options = options with { Human = colour.SelectedIndex == 0 ? 1 : -1 }; SaveOptions(); Update(); Schedule(); };
        root.Loaded += (_, _) => { Update(); Schedule(); board.Focus(); };
        root.IsVisibleChanged += (_, _) => { if (!root.IsVisible) { Cancel(); Save(); } else { Update(); Schedule(); } };
        root.IsHitTestVisibleChanged += (_, _) => { if (!root.IsHitTestVisible) Cancel(); else { Update(); Schedule(); } };
        root.Unloaded += (_, _) => { Cancel(); Save(); };
        root.PreviewKeyDown += (_, args) => { if (args.Key == Key.Z && Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) { Undo(); args.Handled = true; } };
        Update(); return root;
        bool CanPlay() => !busy && !game.Ended && (options.Mode == 1 || game.State.Player == options.Human);
        void Save() => SaveClassic("reversi.json", game.Snapshot());
        void SaveOptions() => SaveClassic("reversi-options.json", options);
        void Cancel() { var old = job; job = null; old?.Cancel(); old?.Dispose(); busy = false; }
        void Play(int at) { var before = game.State.Board.ToArray(); if (!game.Play(at)) return; board.Moved(before); Save(); Update(); Schedule(); }
        void Undo() { Cancel(); if (!game.Undo()) return; while (options.Mode == 0 && game.State.Player != options.Human && game.History.Count > 0) game.Undo(); Save(); Update(); Schedule(); }
        void Update()
        {
            var black = game.State.Board.Count(disc => disc == 1); var white = game.State.Board.Count(disc => disc == -1); score.Text = $"Black   {black}\nWhite   {white}";
            status.Text = busy ? "Computer is thinking…" : game.Ended ? game.Winner == 0 ? $"Draw · {black} each" : (game.Winner == 1 ? "Black" : "White") + $" wins · {black} to {white}" : game.State.Message;
            board.Targets = CanPlay() ? ReversiGame.Legal(game.State, game.State.Player).ToHashSet() : []; board.InvalidateVisual(); undo.IsEnabled = game.History.Count > 0; hint.IsEnabled = CanPlay(); difficulty.Visibility = colour.Visibility = options.Mode == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        async void Schedule(bool hintOnly = false)
        {
            if (root == null || !root.IsLoaded || !root.IsVisible || !root.IsHitTestVisible || busy || game.Ended || !hintOnly && (options.Mode != 0 || game.State.Player == options.Human)) return;
            Cancel(); job = new CancellationTokenSource(); var token = job.Token; var match = game; var snapshot = game.State.Copy(); var level = options.Level; busy = true; Update();
            try
            {
                if (!hintOnly) await Task.Delay(320, token);
                var at = await Task.Run(() => ReversiGame.Computer(snapshot, hintOnly ? 1 : level, token), token);
                if (token.IsCancellationRequested || !ReferenceEquals(match, game) || !root.IsVisible || !root.IsHitTestVisible) return;
                busy = false;
                if (at >= 0) { if (hintOnly) { footer.Text = $"Hint: row {at / 8 + 1}, column {at % 8 + 1}."; board.CursorCell = at; } else Play(at); }
                Update();
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { if (!token.IsCancellationRequested) { busy = false; status.Text = "The computer could not finish. Try a new game."; DockLog.Write("games", "Reversi search failed.", error); } }
        }
    }
}
