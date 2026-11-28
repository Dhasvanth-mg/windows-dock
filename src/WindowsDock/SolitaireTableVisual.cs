using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;

namespace WindowsDock;

internal sealed class SolitaireTableVisual : ClassicCanvas
{
    private readonly Func<SolitaireGame> game;
    private readonly Dictionary<SolitaireSpot, Rect> spots = [];
    private Dictionary<int, Rect> before = [];
    private Point pointerDown;
    private Point dragPoint;
    private bool dragging;
    private SolitaireSpot? pressed;
    private const double CardWidth = 100, CardHeight = 137, Left = 24, ColumnStep = 124, TableauTop = 190;
    internal SolitaireSpot? Selected;
    internal SolitaireHint? Hint;
    internal event Action? DrawRequested;
    internal event Action<SolitaireSpot, SolitaireSpot>? MoveRequested;
    internal event Action<SolitaireSpot>? FoundationRequested;
    internal event Action? HintRequested;
    private int keyboardPile, keyboardCard = -1;
    internal SolitaireTableVisual(Func<SolitaireGame> game)
    {
        CacheMode = new BitmapCache { RenderAtScale = 1.25, SnapsToDevicePixels = true };
        this.game = game; Width = 892; Refresh();
        AutomationProperties.SetName(this, "Solitaire table. Click a card or stack, then a destination. Dragging also works. Double-click sends a top card to a foundation. D draws, H hints, arrows choose piles, Enter selects.");
        Unloaded += (_, _) => CancelDrag(); IsVisibleChanged += (_, _) => { if (!IsVisible) CancelDrag(); };
    }
    private double CardY(SolitaireColumn column, int at) => TableauTop + Math.Min(at, column.Hidden) * 14 + Math.Max(0, at - column.Hidden) * 26;
    internal void Refresh()
    {
        var state = game().State; Height = Math.Max(470, state.Columns.Max(column => CardY(column, Math.Max(0, column.Cards.Count - 1))) + CardHeight + 24); InvalidateVisual();
    }
    internal void BeforeChange() => before = VisibleCards();
    internal void AfterChange() { Selected = null; Hint = null; Refresh(); AnimateChange(); }
    private Dictionary<int, Rect> VisibleCards()
    {
        var result = new Dictionary<int, Rect>(); var state = game().State;
        foreach (var card in state.Stock) result[card] = new Rect(Left, 24, CardWidth, CardHeight);
        foreach (var card in state.Waste) result[card] = new Rect(Left + ColumnStep + 30, 24, CardWidth, CardHeight);
        for (var pile = 0; pile < 4; pile++) foreach (var card in state.Foundations[pile]) result[card] = new Rect(Left + (pile + 3) * ColumnStep, 24, CardWidth, CardHeight);
        for (var column = 0; column < 7; column++) for (var at = 0; at < state.Columns[column].Cards.Count; at++) result[state.Columns[column].Cards[at]] = new Rect(Left + column * ColumnStep, CardY(state.Columns[column], at), CardWidth, CardHeight);
        return result;
    }
    internal void Activate(SolitaireSpot spot)
    {
        Focus();
        if (spot.Kind == 3) { DrawRequested?.Invoke(); return; }
        if (Selected is { } source && game().CanMove(source, spot)) { MoveRequested?.Invoke(source, spot); return; }
        if (spot.Kind == 0 && spot.Card < 0 && game().State.Columns[spot.Pile].Cards.Count > 0) spot = spot with { Card = game().State.Columns[spot.Pile].Cards.Count - 1 };
        Selected = Selected == spot ? null : game().Cards(spot).Length > 0 ? spot : null; Hint = null; InvalidateVisual();
    }
    private SolitaireSpot? Hit(Point point) => spots.Reverse().Where(pair => pair.Value.Contains(point)).Select(pair => (SolitaireSpot?)pair.Key).FirstOrDefault();
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Focus(); pointerDown = e.GetPosition(this); pressed = Hit(pointerDown);
        if (pressed is { } spot)
        {
            if (e.ClickCount == 2 && spot.Kind != 3) { FoundationRequested?.Invoke(spot); pressed = null; }
            else CaptureMouse();
        }
        e.Handled = true; base.OnMouseLeftButtonDown(e);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        dragPoint = e.GetPosition(this);
        dragging = pressed is { } spot && spot.Kind != 3 && game().Cards(spot).Length > 0 && e.LeftButton == MouseButtonState.Pressed && (dragPoint - pointerDown).Length > 5;
        Cursor = dragging ? Cursors.Hand : Cursors.Arrow; if (dragging) InvalidateVisual();
        base.OnMouseMove(e);
    }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        var point = e.GetPosition(this); var source = pressed; var target = Hit(point); CancelDrag();
        if (source is { } from && target is { } to)
        {
            if (from != to && game().CanMove(from, to)) MoveRequested?.Invoke(from, to);
            else if ((point - pointerDown).Length < 6) Activate(to);
        }
        e.Handled = true; base.OnMouseLeftButtonUp(e);
    }
    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
    { if (Hit(e.GetPosition(this)) is { } spot) FoundationRequested?.Invoke(spot); e.Handled = true; base.OnMouseRightButtonDown(e); }
    protected override void OnLostMouseCapture(MouseEventArgs e) { pressed = null; dragging = false; InvalidateVisual(); base.OnLostMouseCapture(e); }
    private void CancelDrag() { pressed = null; dragging = false; if (IsMouseCaptured) ReleaseMouseCapture(); Cursor = Cursors.Arrow; InvalidateVisual(); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.D) { DrawRequested?.Invoke(); e.Handled = true; }
        else if (e.Key == Key.H) { HintRequested?.Invoke(); e.Handled = true; }
        else if (e.Key is Key.Left or Key.Right) { keyboardPile = (keyboardPile + (e.Key == Key.Left ? 12 : 1)) % 13; keyboardCard = -1; InvalidateVisual(); e.Handled = true; }
        else if (e.Key is Key.Up or Key.Down && keyboardPile >= 6)
        {
            var column = game().State.Columns[keyboardPile - 6];
            if (column.Cards.Count > 0) keyboardCard = Math.Clamp((keyboardCard < 0 ? column.Cards.Count - 1 : keyboardCard) + (e.Key == Key.Up ? -1 : 1), column.Hidden, column.Cards.Count - 1);
            InvalidateVisual(); e.Handled = true;
        }
        else if (e.Key is Key.Space or Key.Enter && !e.IsRepeat)
        { Activate(keyboardPile == 0 ? new(3) : keyboardPile == 1 ? new(1) : keyboardPile < 6 ? new(2, keyboardPile - 2) : new(0, keyboardPile - 6, keyboardCard)); e.Handled = true; }
        else if (e.Key == Key.Escape) { Selected = null; InvalidateVisual(); e.Handled = true; }
        base.OnKeyDown(e);
    }
    protected override void OnRender(DrawingContext drawing)
    {
        spots.Clear(); var state = game().State;
        drawing.DrawRoundedRectangle(CasinoArt.Ink("#163D2C"), new Pen(CasinoArt.Ink("#42604B"), 1), new Rect(0, 0, Width, Height), 12, 12);
        var stock = new Rect(Left, 24, CardWidth, CardHeight); spots[new(3)] = stock; Empty(stock, "↻");
        if (state.Stock.Count > 0) { CasinoArt.Card(drawing, new Rect(stock.X + 3, stock.Y + 3, stock.Width, stock.Height), null, true); CasinoArt.Card(drawing, stock, null, true); }
        CasinoArt.Text(drawing, state.Stock.Count + " in stock", new Point(stock.X + CardWidth / 2, 165), 11, CasinoArt.Paper, centered: true);
        var waste = new Rect(Left + ColumnStep, 24, CardWidth + 30, CardHeight); spots[new(1)] = waste;
        var shown = Math.Min(3, state.Waste.Count);
        for (var card = state.Waste.Count - shown; card < state.Waste.Count; card++) Card(state.Waste[card], new Rect(waste.X + (card - state.Waste.Count + shown) * 15, waste.Y, CardWidth, CardHeight), false, new(1), card == state.Waste.Count - 1);
        if (shown > 0) spots[new(1)] = new Rect(waste.X + (shown - 1) * 15, waste.Y, CardWidth, CardHeight);
        for (var pile = 0; pile < 4; pile++)
        {
            var rect = new Rect(Left + (pile + 3) * ColumnStep, 24, CardWidth, CardHeight); var spot = new SolitaireSpot(2, pile); spots[spot] = rect;
            Empty(rect, "♠♥♣♦"[pile].ToString()); if (state.Foundations[pile].Count > 0) Card(state.Foundations[pile][^1], rect, false, spot);
        }
        for (var column = 0; column < 7; column++)
        {
            var cards = state.Columns[column]; var slot = new Rect(Left + column * ColumnStep, TableauTop, CardWidth, CardHeight); spots[new(0, column)] = slot;
            if (cards.Cards.Count == 0) Empty(slot, "K");
            for (var at = 0; at < cards.Cards.Count; at++)
            {
                var rect = new Rect(slot.X, CardY(cards, at), CardWidth, CardHeight); var spot = new SolitaireSpot(0, column, at);
                if (at >= cards.Hidden) spots[spot] = new Rect(rect.X, rect.Y, rect.Width, at == cards.Cards.Count - 1 ? rect.Height : 26);
                Card(cards.Cards[at], rect, at < cards.Hidden, spot);
            }
        }
        if (state.Won) CasinoArt.Text(drawing, "Table cleared", new Point(Width / 2, Height - 38), 22, CasinoArt.Gold, true, true);
        if (dragging && pressed is { } source)
        {
            drawing.PushOpacity(.88); var cards = game().Cards(source);
            for (var card = 0; card < cards.Length; card++) CasinoArt.Card(drawing, new Rect(dragPoint.X - CardWidth / 2, dragPoint.Y - 16 + card * 26, CardWidth, CardHeight), cards[card]);
            drawing.Pop();
        }
        var focus = keyboardPile == 0 ? new SolitaireSpot(3) : keyboardPile == 1 ? new(1) : keyboardPile < 6 ? new(2, keyboardPile - 2) : new(0, keyboardPile - 6, keyboardCard);
        if (IsKeyboardFocused)
        {
            if (!spots.TryGetValue(focus, out var focusRect) && focus.Kind == 0) focusRect = new Rect(Left + focus.Pile * ColumnStep, CardY(state.Columns[focus.Pile], Math.Max(0, keyboardCard < 0 ? state.Columns[focus.Pile].Cards.Count - 1 : keyboardCard)), CardWidth, CardHeight);
            if (!focusRect.IsEmpty && focusRect.Width > 0) { focusRect.Inflate(3, 3); drawing.DrawRoundedRectangle(null, new Pen(CasinoArt.Gold, 1), focusRect, 8, 8); }
        }
        return;

        void Empty(Rect rect, string label)
        { drawing.DrawRoundedRectangle(CasinoArt.Ink("#16000000"), new Pen(CasinoArt.Ink("#6078936D"), 1), rect, 7, 7); CasinoArt.Text(drawing, label, new Point(rect.X + rect.Width / 2, rect.Y + 42), 30, CasinoArt.Ink("#6EA89781"), centered: true); }
        void Card(int card, Rect rect, bool back, SolitaireSpot spot, bool canSelect = true)
        {
            if (Progress < 1 && before.TryGetValue(card, out var old)) { var t = 1 - Math.Pow(1 - Progress, 3); rect = new Rect(old.X + (rect.X - old.X) * t, old.Y + (rect.Y - old.Y) * t, rect.Width, rect.Height); }
            CasinoArt.Card(drawing, rect, back ? null : card, back);
            var selected = canSelect && !back && Selected is { } selection && (selection.Kind == 0 && spot.Kind == 0 && selection.Pile == spot.Pile && spot.Card >= selection.Card || selection.Kind != 0 && selection == spot);
            var hinted = canSelect && !back && Hint is { } hint && (hint.From == spot || hint.To.Kind == spot.Kind && hint.To.Pile == spot.Pile && (spot.Kind != 0 || spot.Card == state.Columns[spot.Pile].Cards.Count - 1));
            if (selected || hinted) drawing.DrawRoundedRectangle(null, new Pen(CasinoArt.Gold, selected ? 3 : 2), rect, 7, 7);
        }
    }
}
