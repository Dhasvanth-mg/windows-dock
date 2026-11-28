using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace WindowsDock;

internal abstract class ClassicCanvas : FrameworkElement
{
    private static readonly DependencyProperty ProgressProperty = DependencyProperty.Register("Progress", typeof(double), typeof(ClassicCanvas), new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsRender));
    private int motionVersion;
    internal double Progress => (double)GetValue(ProgressProperty);
    internal ClassicCanvas()
    {
        Focusable = true; FocusVisualStyle = null; SnapsToDevicePixels = true;
        Unloaded += (_, _) => StopMotion();
        IsVisibleChanged += (_, _) => { if (!IsVisible) StopMotion(); };
        IsHitTestVisibleChanged += (_, _) => { if (!IsHitTestVisible) StopMotion(); };
    }
    internal void AnimateChange()
    {
        StopMotion(); InvalidateVisual();
        if (!IsVisible || !IsHitTestVisible || !SystemParameters.ClientAreaAnimation || SystemParameters.HighContrast) return;
        var version = ++motionVersion; var motion = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(190)) { FillBehavior = FillBehavior.Stop };
        motion.Completed += (_, _) => { if (motionVersion == version) BeginAnimation(ProgressProperty, null); }; BeginAnimation(ProgressProperty, motion);
    }
    internal void StopMotion() { motionVersion++; BeginAnimation(ProgressProperty, null); }
    protected override HitTestResult? HitTestCore(PointHitTestParameters hit) => new Rect(0, 0, Width, Height).Contains(hit.HitPoint) ? new PointHitTestResult(this, hit.HitPoint) : null;
}

internal sealed class ClassicBoardVisual : ClassicCanvas
{
    internal enum BoardKind { Mines, Chess, Reversi }
    private readonly BoardKind kind;
    private readonly Func<MinesGame>? mines;
    private readonly Func<ChessGame>? chess;
    private readonly Func<ReversiGame>? reversi;
    private const double Pad = 24, Cell = 64;
    internal int Selected = -1, CursorCell, Hover = -1;
    internal HashSet<int> Targets = [];
    internal bool Flipped;
    private ChessPosition? previousChess;
    private int[]? previousDiscs;
    internal event Action<int, bool>? Activated;
    internal ClassicBoardVisual(Func<MinesGame> game) { kind = BoardKind.Mines; mines = game; UpdateSize(); AutomationProperties.SetName(this, "Minesweeper board. Arrows move, Space reveals, F flags. Click a number to chord."); }
    internal ClassicBoardVisual(Func<ChessGame> game) { kind = BoardKind.Chess; chess = game; UpdateSize(); AutomationProperties.SetName(this, "Chess board. Select a piece, then its destination. Arrows move, Enter selects."); }
    internal ClassicBoardVisual(Func<ReversiGame> game) { kind = BoardKind.Reversi; reversi = game; UpdateSize(); AutomationProperties.SetName(this, "Reversi board. Dots mark legal moves. Arrows move, Enter places a disc."); }
    internal void UpdateSize()
    {
        Width = kind == BoardKind.Mines ? mines!().State.Columns * 32 + Pad * 2 : Cell * 8 + Pad * 2;
        Height = kind == BoardKind.Mines ? mines!().State.Rows * 32 + Pad * 2 : Cell * 8 + Pad * 2; InvalidateVisual();
    }
    internal void Moved(ChessPosition before) { previousChess = before; AnimateChange(); }
    internal void Moved(int[] before) { previousDiscs = before; AnimateChange(); }
    internal void Activate(int index, bool flag = false) { Focus(); CursorCell = index; Activated?.Invoke(index, flag); InvalidateVisual(); }
    private int Columns => kind == BoardKind.Mines ? mines!().State.Columns : 8;
    private int Rows => kind == BoardKind.Mines ? mines!().State.Rows : 8;
    private double Step => kind == BoardKind.Mines ? 32 : Cell;
    private int CellAt(Point point)
    {
        var x = (int)Math.Floor((point.X - Pad) / Step); var y = (int)Math.Floor((point.Y - Pad) / Step);
        if (x < 0 || x >= Columns || y < 0 || y >= Rows) return -1;
        return kind == BoardKind.Chess ? Flipped ? y * 8 + 7 - x : (7 - y) * 8 + x : y * Columns + x;
    }
    private Rect Box(int at)
    {
        var x = at % Columns; var y = at / Columns;
        if (kind == BoardKind.Chess) { if (Flipped) x = 7 - x; else y = 7 - y; }
        return new(Pad + x * Step, Pad + y * Step, Step, Step);
    }
    protected override void OnMouseMove(MouseEventArgs e) { var at = CellAt(e.GetPosition(this)); if (at != Hover) { Hover = at; InvalidateVisual(); } base.OnMouseMove(e); }
    protected override void OnMouseLeave(MouseEventArgs e) { Hover = -1; InvalidateVisual(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseButtonEventArgs e)
    { var at = CellAt(e.GetPosition(this)); if (at >= 0 && e.ChangedButton is MouseButton.Left or MouseButton.Right) { Activate(at, e.ChangedButton == MouseButton.Right); e.Handled = true; } base.OnMouseDown(e); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key is Key.Left or Key.Right or Key.Up or Key.Down)
        {
            var x = CursorCell % Columns; var y = CursorCell / Columns;
            var signX = kind == BoardKind.Chess && Flipped ? -1 : 1; var signY = kind == BoardKind.Chess && !Flipped ? -1 : 1;
            x = Math.Clamp(x + (e.Key == Key.Left ? -signX : e.Key == Key.Right ? signX : 0), 0, Columns - 1);
            y = Math.Clamp(y + (e.Key == Key.Up ? -signY : e.Key == Key.Down ? signY : 0), 0, Rows - 1); CursorCell = y * Columns + x;
            AutomationProperties.SetHelpText(this, kind == BoardKind.Chess ? ChessRules.Square(CursorCell) : $"Row {y + 1}, column {x + 1}"); InvalidateVisual(); e.Handled = true;
        }
        else if (e.Key is Key.Space or Key.Enter or Key.F && !e.IsRepeat) { Activate(CursorCell, e.Key == Key.F); e.Handled = true; }
        base.OnKeyDown(e);
    }
    protected override void OnRender(DrawingContext drawing)
    {
        drawing.DrawRectangle(CasinoArt.Ink("#0B0B0A"), null, new Rect(0, 0, Width, Height));
        if (kind == BoardKind.Mines) DrawMines(drawing);
        else if (kind == BoardKind.Chess) DrawChess(drawing); else DrawReversi(drawing);
        if (IsKeyboardFocused) { var rect = Box(CursorCell); rect.Inflate(-2, -2); drawing.DrawRectangle(null, new Pen(CasinoArt.Ink("#E2B65B"), 2), rect); }
    }
    private void DrawMines(DrawingContext drawing)
    {
        var game = mines!(); var state = game.State; var colours = new[] { "#ECE8DE", "#9CC9E3", "#9CCEAC", "#EAA394", "#C3B2E0", "#E0BC8D", "#8FD4C9", "#D4CFC4", "#CBC0A6" };
        for (var at = 0; at < state.Mines.Length; at++)
        {
            var box = Box(at); box.Inflate(-1, -1); var open = state.Open[at]; var center = new Point(box.X + box.Width / 2, box.Y + box.Height / 2);
            drawing.DrawRoundedRectangle(CasinoArt.Ink(at == state.Exploded ? "#783A35" : open ? "#171817" : at == Hover ? "#45433E" : "#302F2B"), new Pen(CasinoArt.Ink(open ? "#242723" : "#45433D"), .7), box, 3, 3);
            if (state.Mines[at] && (state.Lost || open))
            {
                for (var ray = 0; ray < 8; ray++) { var angle = ray * Math.PI / 4; drawing.DrawLine(new Pen(CasinoArt.Paper, 1.4), new Point(center.X + Math.Cos(angle) * 5, center.Y + Math.Sin(angle) * 5), new Point(center.X + Math.Cos(angle) * 10, center.Y + Math.Sin(angle) * 10)); }
                drawing.DrawEllipse(CasinoArt.Paper, null, center, 6, 6); drawing.DrawEllipse(CasinoArt.Ink("#333B32"), null, new Point(center.X - 1.5, center.Y - 2), 1.5, 1.5);
            }
            else if (state.Flags[at])
            {
                drawing.DrawLine(new Pen(CasinoArt.Paper, 1.8), new Point(center.X - 4, center.Y - 9), new Point(center.X - 4, center.Y + 9));
                var flag = Geometry.Parse($"M {center.X - 4},{center.Y - 9} l 13,5 -13,5 Z"); drawing.DrawGeometry(CasinoArt.Ink("#E8B661"), null, flag);
                drawing.DrawLine(new Pen(CasinoArt.Paper, 1.8), new Point(center.X - 8, center.Y + 9), new Point(center.X + 2, center.Y + 9));
                if (state.Lost && !state.Mines[at]) { drawing.DrawLine(new Pen(CasinoArt.Red, 2), box.TopLeft, box.BottomRight); drawing.DrawLine(new Pen(CasinoArt.Red, 2), box.TopRight, box.BottomLeft); }
            }
            else if (open && game.Adjacent(at) is var count && count > 0) CasinoArt.Text(drawing, count.ToString(), new Point(center.X, box.Y + 3), 20, CasinoArt.Ink(colours[count]), true, true);
        }
        if (Progress < 1) { drawing.PushOpacity((1 - Progress) * .1); drawing.DrawRectangle(CasinoArt.Paper, null, new Rect(Pad, Pad, Width - Pad * 2, Height - Pad * 2)); drawing.Pop(); }
    }
    private void DrawChess(DrawingContext drawing)
    {
        var position = chess!().Position; var checkedKing = ChessRules.InCheck(position, position.White) ? Array.IndexOf(position.Board, position.White ? 6 : -6) : -1;
        for (var at = 0; at < 64; at++)
        {
            var box = Box(at); drawing.DrawRectangle(CasinoArt.Ink((at % 8 + at / 8) % 2 == 0 ? "#657160" : "#C5BBA6"), null, box);
            if (at == position.LastFrom || at == position.LastTo) drawing.DrawRectangle(CasinoArt.Ink("#50DDBE65"), null, box);
            if (at == checkedKing) drawing.DrawRectangle(CasinoArt.Ink("#A0AD5147"), null, box);
            if (at == Selected) drawing.DrawRectangle(null, new Pen(CasinoArt.Gold, 3), new Rect(box.X + 1.5, box.Y + 1.5, Cell - 3, Cell - 3));
            if (Targets.Contains(at)) { var center = new Point(box.X + Cell / 2, box.Y + Cell / 2); if (position.Board[at] == 0) drawing.DrawEllipse(CasinoArt.Ink("#600D281B"), null, center, 7, 7); else drawing.DrawEllipse(null, new Pen(CasinoArt.Ink("#C0D8AE4B"), 3), center, 28, 28); }
            if (at % 8 == (Flipped ? 7 : 0)) CasinoArt.Text(drawing, (at / 8 + 1).ToString(), new Point(6, box.Y + 24), 11, CasinoArt.Paper);
            if (at / 8 == (Flipped ? 7 : 0)) CasinoArt.Text(drawing, ((char)('a' + at % 8)).ToString(), new Point(box.X + Cell / 2, Height - 20), 11, CasinoArt.Paper, centered: true);
        }
        for (var at = 0; at < 64; at++)
        {
            var piece = position.Board[at]; if (piece == 0) continue; var box = Box(at);
            if (previousChess != null && at == position.LastTo && Progress < 1)
            {
                var from = Box(position.LastFrom); var t = 1 - Math.Pow(1 - Progress, 3); box = new Rect(from.X + (box.X - from.X) * t, from.Y + (box.Y - from.Y) * t, Cell, Cell);
            }
            ChessPieceArt.Draw(drawing, piece, box);
        }
    }
    private void DrawReversi(DrawingContext drawing)
    {
        var game = reversi!(); var board = game.State.Board;
        for (var at = 0; at < 64; at++)
        {
            var box = Box(at); drawing.DrawRectangle(CasinoArt.Ink(at == Hover && Targets.Contains(at) ? "#375D48" : "#234533"), new Pen(CasinoArt.Ink("#4B6451"), .7), box);
            var center = new Point(box.X + Cell / 2, box.Y + Cell / 2); var piece = board[at]; var scale = 1d;
            if (previousDiscs != null && previousDiscs[at] != piece && piece != 0 && Progress < 1)
            { if (previousDiscs[at] != 0) { piece = Progress < .5 ? previousDiscs[at] : piece; scale = Math.Max(.08, Math.Abs(Math.Cos(Progress * Math.PI))); } else scale = .7 + .3 * Progress; }
            if (piece != 0)
            {
                drawing.DrawEllipse(CasinoArt.Ink("#45000000"), null, new Point(center.X + 1, center.Y + 3), 24 * scale, 24);
                drawing.DrawEllipse(CasinoArt.Ink(piece == 1 ? "#22241F" : "#EEE5D1"), new Pen(CasinoArt.Ink(piece == 1 ? "#5D6355" : "#FFF6E2"), 1), center, 24 * scale, 24);
                if (at == game.State.Last) drawing.DrawEllipse(CasinoArt.Gold, null, center, 3, 3);
            }
            else if (Targets.Contains(at)) drawing.DrawEllipse(CasinoArt.Ink("#609EB293"), null, center, 5, 5);
            if (at is 18 or 21 or 42 or 45) drawing.DrawEllipse(CasinoArt.Ink("#9CA98A"), null, new Point(box.Left, box.Top), 2, 2);
        }
    }
}

internal static class ChessPieceArt
{
    private static readonly Dictionary<int, DrawingGroup> pieces = Enumerable.Range(1, 6).SelectMany(type => new[] { type, -type }).ToDictionary(type => type, Make);
    internal static void Draw(DrawingContext drawing, int piece, Rect box)
    { drawing.PushTransform(new TranslateTransform(box.X, box.Y)); drawing.PushTransform(new ScaleTransform(box.Width / 64, box.Height / 64)); drawing.DrawDrawing(pieces[piece]); drawing.Pop(); drawing.Pop(); }
    private static DrawingGroup Make(int piece)
    {
        var group = new DrawingGroup(); var fill = CasinoArt.Ink(piece > 0 ? "#F5EAD4" : "#282D27"); var line = new Pen(CasinoArt.Ink(piece > 0 ? "#534D3D" : "#D1C8AD"), 1.4);
        using (var drawing = group.Open())
        {
            var type = Math.Abs(piece); drawing.DrawEllipse(CasinoArt.Ink("#30000000"), null, new Point(33, 55), 21, 4);
            if (type == 1) { drawing.DrawEllipse(fill, line, new Point(32, 21), 8, 8); drawing.DrawGeometry(fill, line, Geometry.Parse("M26,29 L38,29 Q35,39 43,47 L21,47 Q29,39 26,29 Z")); }
            else if (type == 2) { drawing.DrawGeometry(fill, line, Geometry.Parse("M19,48 L20,38 Q24,34 30,31 L21,30 L17,26 L23,15 L31,12 L38,9 L38,16 Q50,25 45,39 L45,48 Z")); drawing.DrawEllipse(piece > 0 ? CasinoArt.Dark : CasinoArt.Paper, null, new Point(29, 22), 1.9, 1.9); drawing.DrawLine(line, new Point(20, 28), new Point(26, 29)); }
            else if (type == 3) { drawing.DrawGeometry(fill, line, Geometry.Parse("M32,10 C16,23 18,29 28,33 Q28,40 21,47 L43,47 Q36,40 36,33 C46,29 48,23 32,10 Z")); drawing.DrawLine(line, new Point(30, 19), new Point(37, 26)); }
            else if (type == 4) drawing.DrawGeometry(fill, line, Geometry.Parse("M18,14 L25,14 L25,21 L29,21 L29,14 L35,14 L35,21 L39,21 L39,14 L46,14 L44,29 L39,32 L41,47 L23,47 L25,32 L20,29 Z"));
            else if (type == 5) { drawing.DrawGeometry(fill, line, Geometry.Parse("M18,20 L25,27 L27,16 L32,25 L37,16 L39,27 L46,20 L41,36 L37,39 L42,47 L22,47 L27,39 L23,36 Z")); foreach (var x in new[] { 18, 27, 37, 46 }) drawing.DrawEllipse(fill, line, new Point(x, x is 27 or 37 ? 15 : 19), 2.4, 2.4); }
            else { drawing.DrawGeometry(fill, line, Geometry.Parse("M29,8 L35,8 L35,13 L40,13 L40,18 L35,18 L35,23 C46,20 46,32 38,35 L39,42 L43,47 L21,47 L25,42 L26,35 C18,32 18,20 29,23 L29,18 L24,18 L24,13 L29,13 Z")); }
            drawing.DrawRoundedRectangle(fill, line, new Rect(20, 47, 24, 5), 1.5, 1.5); drawing.DrawRoundedRectangle(fill, line, new Rect(16, 52, 32, 5), 1.5, 1.5);
        }
        group.Freeze(); return group;
    }
}
