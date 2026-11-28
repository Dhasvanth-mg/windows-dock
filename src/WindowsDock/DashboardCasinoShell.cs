using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace WindowsDock;

public partial class DashboardWindow
{
    private enum CasinoRoom { Lobby, Poker, Table, Tournament, Practice, Review, Records, Settings }
    private CasinoRoom casinoRoom;
    private Action<CasinoRoom>? casinoNavigate;
    private Action? casinoRefreshWallet;
    private sealed record CasinoViewPreferences(bool Expanded = true);

    private void OpenCasinoRoom(CasinoRoom room, CasinoGame? game = null)
    {
        var inCasino = currentPage == DashboardPage.Play && playGame == 2 && casinoNavigate != null && IsVisible && !surfaceHidden;
        if (room == CasinoRoom.Table && DockCasino.Load().Round is { } active) casinoLast = active.Game;
        else if (game is { } chosen) casinoLast = chosen;
        casinoRoom = room;
        playGame = 2;
        if (inCasino) casinoNavigate!(room);
        else { ShowDockDashboard(); ShowPage(DashboardPage.Play); }
    }

    private FrameworkElement CasinoStage()
    {
        var root = new DockPanel { LastChildFill = true };
        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var title = Text("Casino", 21, AssistantInk, true);
        var balance = Text("", 20, AssistantInk, true);
        var normalSize = new Size(Width, Height);
        var expanded = false;
        var wantsExpanded = (DockData.Read<CasinoViewPreferences>("casino-view.json") ?? new()).Expanded;
        var expand = IconButton(0xE740, "Expand casino");
        expand.Margin = new Thickness(12, 0, 0, 0);
        DockPanel.SetDock(expand, Dock.Right);
        top.Children.Add(expand);
        var account = new StackPanel { Orientation = Orientation.Horizontal };
        account.Children.Add(new CasinoChipVisual(25) { Width = 28, Height = 28, Margin = new Thickness(0, 0, 8, 0) });
        account.Children.Add(balance);
        var unit = Text(" play chips", 12, AssistantSecondary);
        unit.Margin = new Thickness(6, 0, 0, 0);
        unit.VerticalAlignment = VerticalAlignment.Center;
        account.Children.Add(unit);
        DockPanel.SetDock(account, Dock.Right);
        top.Children.Add(account);
        top.Children.Add(title);
        DockPanel.SetDock(top, Dock.Top);
        root.Children.Add(top);
        var navigation = new WrapPanel { Margin = new Thickness(0, 0, 0, 16) };
        var routes = new[] { ("Lobby", CasinoRoom.Lobby), ("Poker", CasinoRoom.Poker), ("Records", CasinoRoom.Records), ("Settings", CasinoRoom.Settings) };
        var buttons = new Dictionary<CasinoRoom, Button>();
        Button leave = null!;
        var host = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Top };
        CancellationTokenSource? routeLifetime = null;
        Action updateWallet = () => balance.Text = DockCasino.Load().Balance.ToString("#,0.##");
        foreach (var (label, target) in routes)
        {
            var room = target;
            var button = QuietButton(label, () => Navigate(room));
            button.Margin = new Thickness(0, 0, 24, 0);
            buttons[room] = button;
            navigation.Children.Add(button);
        }
        leave = QuietButton("Back to lobby", () => Navigate(CasinoRoom.Lobby));
        leave.Margin = new Thickness(6, 0, 0, 0);
        navigation.Children.Add(leave);
        DockPanel.SetDock(navigation, Dock.Top);
        root.Children.Add(navigation);
        root.Children.Add(host);
        Action<CasinoRoom> routeAction = Navigate;
        casinoNavigate = routeAction;
        casinoRefreshWallet = updateWallet;
        root.Unloaded += (_, _) =>
        {
            host.BeginAnimation(OpacityProperty, null);
            routeLifetime?.Cancel();
            routeLifetime?.Dispose();
            if (casinoNavigate == routeAction) { casinoNavigate = null; casinoRefreshWallet = null; }
            if (expanded) { Width = normalSize.Width; Height = normalSize.Height; }
        };
        root.Loaded += (_, _) => { if (!expanded) normalSize = new Size(Width, Height); if (wantsExpanded) ResizeCasino(true); };
        expand.Click += (_, _) => ToggleSize();
        root.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == System.Windows.Input.Key.F11) { args.Handled = true; ToggleSize(); }
        };
        void ToggleSize()
        {
            wantsExpanded = !expanded;
            ResizeCasino(wantsExpanded);
            try { DockData.Save("casino-view.json", new CasinoViewPreferences(wantsExpanded)); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
        root.IsVisibleChanged += (_, _) =>
        {
            if (!root.IsVisible) { host.BeginAnimation(OpacityProperty, null); routeLifetime?.Cancel(); }
            else if (routeLifetime?.IsCancellationRequested == true) Navigate(casinoRoom);
        };
        root.IsHitTestVisibleChanged += (_, _) =>
        {
            if (!root.IsHitTestVisible) { host.BeginAnimation(OpacityProperty, null); routeLifetime?.Cancel(); }
            else if (root.IsVisible && routeLifetime?.IsCancellationRequested == true) Navigate(casinoRoom);
        };
        Navigate(casinoRoom);
        return root;

        void ResizeCasino(bool value)
        {
            expanded = value;
            if (value)
            {
                Width = Math.Min(1120, TaskbarScreen().WorkingArea.Width / VisualTreeHelper.GetDpi(this).DpiScaleX - 24);
                Height = Math.Min(780, MaxHeight);
            }
            else { Width = normalSize.Width; Height = normalSize.Height; }
            AutomationProperties.SetName(expand, expanded ? "Compact casino" : "Expand casino");
            expand.ToolTip = expanded ? "Compact casino" : "Expand casino";
        }

        void Navigate(CasinoRoom room)
        {
            routeLifetime?.Cancel();
            routeLifetime?.Dispose();
            routeLifetime = new CancellationTokenSource();
            casinoRoom = room;
            updateWallet();
            var selected = room is CasinoRoom.Tournament or CasinoRoom.Practice or CasinoRoom.Review ? CasinoRoom.Poker : room;
            foreach (var pair in buttons)
            {
                pair.Value.Foreground = pair.Key == selected ? AssistantInk : AssistantSecondary;
                pair.Value.FontWeight = pair.Key == selected ? FontWeights.SemiBold : FontWeights.Normal;
            }
            leave.Visibility = room is CasinoRoom.Lobby or CasinoRoom.Poker ? Visibility.Collapsed : Visibility.Visible;
            title.Text = room switch { CasinoRoom.Tournament => "Poker · Tournament", CasinoRoom.Practice => "Poker · Practice",
                CasinoRoom.Review => "Poker · Hand review", CasinoRoom.Table => CasinoTables.First(table => table.Game == casinoLast).Name, _ => "Casino" };
            host.Content = room switch
            {
                CasinoRoom.Table => CasinoGameStage(),
                CasinoRoom.Tournament => PokerTournamentStage(),
                CasinoRoom.Practice => PokerPracticeStage(routeLifetime.Token),
                CasinoRoom.Review => PokerReviewStage(routeLifetime.Token),
                CasinoRoom.Poker => CasinoPokerLobby(),
                CasinoRoom.Records => CasinoRecordsStage(false),
                CasinoRoom.Settings => CasinoRecordsStage(true),
                _ => CasinoLobby()
            };
            if (SystemParameters.ClientAreaAnimation && !SystemParameters.HighContrast && !DockCasino.Load().Instant)
                host.BeginAnimation(OpacityProperty, new DoubleAnimation(.35, 1, TimeSpan.FromMilliseconds(180)) { FillBehavior = FillBehavior.Stop });
        }
    }

    private FrameworkElement CasinoLobby()
    {
        var wallet = DockCasino.Load();
        var content = new StackPanel();
        if (wallet.Round is { } active)
        {
            var resume = ActionButton("Resume " + CasinoTables.First(item => item.Game == active.Game).Name,
                () => OpenCasinoRoom(CasinoRoom.Table, active.Game));
            resume.Margin = new Thickness(0, 0, 0, 14);
            MarkPrimary(resume, true);
            content.Children.Add(resume);
        }
        var items = new List<FrameworkElement>
        {
            CasinoGameTile("Poker room", "Cash games, tournaments, practice and replays", CasinoGame.Holdem,
                () => OpenCasinoRoom(CasinoRoom.Poker), false)
        };
        foreach (var table in CasinoTables.Where(table => table.Game != CasinoGame.Holdem))
        {
            var game = table.Game;
            var locked = wallet.Round != null && wallet.Round.Game != game;
            items.Add(CasinoGameTile(table.Name, table.Game switch
            {
                CasinoGame.Blackjack => "Beat the dealer · blackjack pays 3:2",
                CasinoGame.EuropeanRoulette => "Single zero · choose your pocket",
                CasinoGame.AmericanRoulette => "Double zero · 38 pockets",
                CasinoGame.Slots => "Three reels · five original symbols",
                CasinoGame.Baccarat => "Player, banker or tie",
                CasinoGame.Craps => "Roll the dice · make your point",
                CasinoGame.SicBo => "Three dice · big, small or triple",
                CasinoGame.Keno => "Pick four · twenty numbers drawn",
                CasinoGame.VideoPoker => "Hold, draw · Jacks or Better",
                _ => "Three cards · ante and play"
            }, game, () => OpenCasinoRoom(CasinoRoom.Table, game), locked));
        }
        content.Children.Add(CasinoGallery(items));
        return content;
    }

    private FrameworkElement CasinoPokerLobby()
    {
        var content = new StackPanel();
        var wallet = DockCasino.Load();
        var tournament = DockPokerTournament.Load().Current;
        var practice = DockPokerPractice.Load();
        var caption = Text("One poker room. Choose how you want to play.", 14, AssistantSecondary);
        caption.Margin = new Thickness(0, 0, 0, 14);
        content.Children.Add(caption);
        var items = new List<FrameworkElement>
        {
            CasinoGameTile("Cash Hold’em", wallet.Round is { Game: CasinoGame.Holdem } ? "Your saved hand is waiting" : "Heads-up · your casino bankroll",
                CasinoGame.Holdem, () => OpenCasinoRoom(CasinoRoom.Table, CasinoGame.Holdem), wallet.Round is { Game: not CasinoGame.Holdem }),
            CasinoGameTile("Tournament", tournament is { Active: true } ? "Resume your " + tournament.Stage.ToString().ToLowerInvariant() : "Four entrants · rising blinds · a place in the final",
                CasinoGame.Holdem, () => OpenCasinoRoom(CasinoRoom.Tournament), false, "tournament"),
            CasinoGameTile("Practice table", practice.Round == null ? "Separate chips · equity calculator" : "Resume your practice hand",
                CasinoGame.Holdem, () => OpenCasinoRoom(CasinoRoom.Practice), false, "practice"),
            CasinoGameTile("Hand review", "Replay cash, tournament and practice hands",
                CasinoGame.Holdem, () => OpenCasinoRoom(CasinoRoom.Review), false, "review"),
            CasinoGameTile("Video poker", "Five cards · hold and draw", CasinoGame.VideoPoker,
                () => OpenCasinoRoom(CasinoRoom.Table, CasinoGame.VideoPoker), wallet.Round is { Game: not CasinoGame.VideoPoker }),
            CasinoGameTile("Three-card poker", "Ante, play or fold", CasinoGame.ThreeCardPoker,
                () => OpenCasinoRoom(CasinoRoom.Table, CasinoGame.ThreeCardPoker), wallet.Round is { Game: not CasinoGame.ThreeCardPoker })
        };
        content.Children.Add(CasinoGallery(items));
        return content;
    }

    private FrameworkElement CasinoGameTile(string name, string detail, CasinoGame game, Action open, bool locked, string variation = "")
    {
        var body = new StackPanel();
        body.Children.Add(new CasinoPoster(game, variation) { Height = 135, HorizontalAlignment = HorizontalAlignment.Stretch });
        var caption = new StackPanel { Margin = new Thickness(14, 0, 14, 14) };
        caption.Children.Add(Text(name, 17, AssistantInk, true));
        var note = Text(locked ? "Finish the current cash hand to play" : detail, 11.5, AssistantSecondary);
        note.TextWrapping = TextWrapping.Wrap;
        note.Margin = new Thickness(0, 5, 0, 0);
        caption.Children.Add(note);
        body.Children.Add(caption);
        var button = PlainButton(body, name, open);
        button.Padding = new Thickness(0);
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.VerticalContentAlignment = VerticalAlignment.Top;
        button.Background = Brush("#101410");
        button.BorderBrush = Brush("#2B342B");
        button.BorderThickness = new Thickness(1);
        button.Margin = new Thickness(0, 0, 12, 12);
        button.IsEnabled = !locked;
        button.Opacity = locked ? .42 : 1;
        AutomationProperties.SetHelpText(button, detail);
        return button;
    }
    private FrameworkElement CasinoGallery(List<FrameworkElement> items)
    {
        var gallery = new Grid();
        var columns = 0;
        void Arrange()
        {
            var next = gallery.ActualWidth >= 820 ? 3 : gallery.ActualWidth >= 520 ? 2 : 1;
            if (columns == next) return;
            columns = next;
            gallery.ColumnDefinitions.Clear(); gallery.RowDefinitions.Clear();
            for (var index = 0; index < columns; index++) gallery.ColumnDefinitions.Add(new ColumnDefinition());
            for (var index = 0; index < (items.Count + columns - 1) / columns; index++) gallery.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (var index = 0; index < items.Count; index++) { Grid.SetRow(items[index], index / columns); Grid.SetColumn(items[index], index % columns); }
        }
        foreach (var item in items) gallery.Children.Add(item);
        gallery.SizeChanged += (_, _) => Arrange();
        Arrange();
        return gallery;
    }

    private FrameworkElement CasinoRecordsStage(bool settings)
    {
        var prior = casinoExtra;
        casinoExtra = settings ? 2 : 0;
        var game = CasinoGameStage(recordsOnly: true);
        casinoExtra = prior;
        return game;
    }
}
