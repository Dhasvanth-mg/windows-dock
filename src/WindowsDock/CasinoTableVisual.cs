using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;

namespace WindowsDock;

internal sealed class CasinoTableVisual : FrameworkElement
{
    internal static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(nameof(Progress), typeof(double),
        typeof(CasinoTableVisual), new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsRender));
    internal double Progress { get => (double)GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }
    internal CasinoFrame Frame { get; }
    internal CasinoFrame? Previous { get; set; }
    internal event Action<int>? HoldToggled;
    private readonly Color felt;
    private DrawingGroup? feltDrawing;
    private bool feltHighContrast;
    private readonly List<(Rect Area, int Index)> heldCards = [];
    private static readonly Brush Ivory = CasinoArt.Ink("#F0EADD"), Muted = CasinoArt.Ink("#AEBCAC");
    private static readonly int[] WheelOrder = [0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10,
        5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26];
    private static readonly HashSet<int> Reds = [1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36];
    internal CasinoTableVisual(CasinoFrame frame, Color felt)
    {
        Frame = frame;
        this.felt = felt;
        Width = 800;
        Height = 400;
        SnapsToDevicePixels = true;
        Focusable = frame.Game == CasinoGame.VideoPoker && frame.Live;
        AutomationProperties.SetName(this, frame.Game + " table. Your cards " + DockCasino.Hand(frame.Player) +
            ". Board " + DockCasino.Hand(frame.Board) + ". " + frame.Detail);
        ToolTip = frame.Game == CasinoGame.VideoPoker && frame.Live ? "Click a card to hold it. Keys 1 to 5 also work." : null;
    }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs args)
    {
        var point = args.GetPosition(this);
        foreach (var card in heldCards)
            if (card.Area.Contains(point)) { Focus(); HoldToggled?.Invoke(card.Index); args.Handled = true; break; }
        base.OnMouseLeftButtonDown(args);
    }
    protected override void OnKeyDown(KeyEventArgs args)
    {
        var index = args.Key is >= Key.D1 and <= Key.D5 ? args.Key - Key.D1 : args.Key is >= Key.NumPad1 and <= Key.NumPad5 ? args.Key - Key.NumPad1 : -1;
        if (index >= 0 && Frame.Game == CasinoGame.VideoPoker && Frame.Live) { HoldToggled?.Invoke(index); args.Handled = true; }
        base.OnKeyDown(args);
    }
    protected override void OnRender(DrawingContext drawing)
    {
        heldCards.Clear();
        drawing.PushClip(new RectangleGeometry(new Rect(0, 0, 800, 400), 14, 14));
        drawing.DrawRectangle(CasinoArt.Ink("#0B100E"), null, new Rect(0, 0, 800, 400));
        if (Frame.Game == CasinoGame.Slots) Slots(drawing);
        else if (Frame.Game is CasinoGame.EuropeanRoulette or CasinoGame.AmericanRoulette) Roulette(drawing);
        else if (Frame.Game is CasinoGame.Craps or CasinoGame.SicBo) Dice(drawing);
        else if (Frame.Game == CasinoGame.Keno) Keno(drawing);
        else Cards(drawing);
        Result(drawing);
        drawing.Pop();
    }
    private void Felt(DrawingContext drawing)
    {
        if (feltDrawing == null || feltHighContrast != SystemParameters.HighContrast)
        {
            feltHighContrast = SystemParameters.HighContrast;
            var cached = new DrawingGroup();
            using (var context = cached.Open()) DrawFelt(context);
            cached.Freeze();
            feltDrawing = cached;
        }
        drawing.DrawDrawing(feltDrawing);
    }
    private void DrawFelt(DrawingContext drawing)
    {
        var material = new RadialGradientBrush(Color.FromRgb((byte)Math.Min(255, felt.R + 12), (byte)Math.Min(255, felt.G + 18), (byte)Math.Min(255, felt.B + 12)), felt);
        if (SystemParameters.HighContrast) material = new RadialGradientBrush(SystemColors.WindowColor, SystemColors.WindowColor);
        drawing.DrawRoundedRectangle(CasinoArt.Ink("#080A08"), new Pen(CasinoArt.Ink("#37352E"), 12), new Rect(33, 53, 734, 293), 145, 145);
        drawing.DrawRoundedRectangle(material, new Pen(CasinoArt.Ink("#63563A"), 1), new Rect(42, 61, 716, 277), 137, 137);
        drawing.DrawRoundedRectangle(null, new Pen(CasinoArt.Ink("#306D9A78"), 1), new Rect(59, 76, 682, 247), 122, 122);
        drawing.PushClip(new RectangleGeometry(new Rect(42, 61, 716, 277), 137, 137));
        for (var y = 90; y < 320; y += 12)
            for (var x = 100 + (y % 24); x < 701; x += 21)
                drawing.DrawEllipse(CasinoArt.Ink("#08EBF2DD"), null, new Point(x, y), .5, .5);
        drawing.Pop();
    }
    private void Cards(DrawingContext drawing)
    {
        Felt(drawing);
        var poker = Frame.Game == CasinoGame.Holdem;
        var video = Frame.Game == CasinoGame.VideoPoker;
        var dealer = Frame.Dealer.Length > 0 ? Frame.Dealer : poker ? new int?[] { null, null } : [];
        CasinoArt.Text(drawing, poker ? Frame.Rival : Frame.Game == CasinoGame.Baccarat ? "Banker" : video ? "Jacks or Better · 9 / 6" : "Dealer", new Point(400, 9), 14, Ivory, true, true);
        if (Frame.RivalStack is { } rivalStack) CasinoArt.Text(drawing, rivalStack.ToString("#,0", CultureInfo.CurrentCulture) + " at table", new Point(400, 29), 11, Muted, centered: true);
        if (!video)
            Group(drawing, dealer, "dealer", poker ? 54 : 77, poker ? 41 : 57, poker ? 59 : 80, Previous?.Dealer ?? []);
        if (poker)
        {
            var board = Enumerable.Range(0, 5).Select(index => index < Frame.Board.Length ? (int?)Frame.Board[index] : null).ToArray();
            Group(drawing, board, "board", 158, 61, 84, Previous?.Board.Select(value => (int?)value).ToArray() ?? []);
            CasinoArt.Text(drawing, Frame.Street.Length == 0 ? "Community cards" : Frame.Street, new Point(400, 137), 11, Muted, centered: true);
        }
        var player = Frame.Player.Length > 0 ? Frame.Player.Select(value => (int?)value).ToArray() : new int?[video ? 5 : 2];
        Group(drawing, player, "player", poker ? 269 : video ? 160 : 237, video ? 77 : 65, video ? 107 : 90,
            Previous?.Player.Select(value => (int?)value).ToArray() ?? []);
        var playerCaption = Frame.Game == CasinoGame.Baccarat ? "Player" : video ? Frame.Live ? "Select cards to hold" : "Your hand" : "You";
        if (Frame.PlayerStack is { } playerStack) playerCaption += " · " + playerStack.ToString("#,0", CultureInfo.CurrentCulture) + " at table";
        CasinoArt.Text(drawing, playerCaption, new Point(400, poker ? 370 : video ? 290 : 335), 13, Ivory, true, true);
        for (var index = 0; index < 3; index++) CasinoArt.Card(drawing, new Rect(661 + index * 2, 75 - index * 2, 32, 45), null, true);
        if (Frame.Pot > 0)
        {
            CasinoArt.Stack(drawing, new Point(620, 211), Math.Min(7, (int)(Frame.Pot / 10) + 2));
            CasinoArt.Stack(drawing, new Point(646, 215), 3, 10);
            CasinoArt.Text(drawing, "Pot " + Frame.Pot.ToString("#,0", CultureInfo.CurrentCulture), new Point(633, 238), 13, Ivory, true, true);
        }
        if (poker)
        {
            var button = Frame.Button ? new Point(305, 314) : new Point(471, 82);
            drawing.DrawEllipse(CasinoArt.Paper, new Pen(CasinoArt.Gold, 1), button, 12, 12);
            CasinoArt.Text(drawing, "D", new Point(button.X, button.Y - 8), 12, CasinoArt.Dark, true, true);
        }
        if (Progress < 1 && Previous != null && Frame.Pot > Previous.Pot)
            FlyingChips(drawing, new Point(400, 340), new Point(630, 210), Math.Min(1, Progress / .7));
    }
    private void Group(DrawingContext drawing, int?[] values, string name, double y, double width, double height, int?[] old)
    {
        var gap = 9d;
        if (values.Length > 7) { width = Math.Min(width, 550d / values.Length - 4); height = width * 1.38; gap = 4; }
        var left = (800 - (width + gap) * values.Length + gap) / 2;
        for (var index = 0; index < values.Length; index++)
        {
            var value = values[index];
            var held = name == "player" && Frame.Held?.Contains(index) == true;
            var box = new Rect(left + (width + gap) * index, y - (held ? 12 : 0), width, height);
            var actualBack = name == "dealer" && value == null;
            var isNew = Previous != null && (!Previous.Live && Frame.Live || index >= old.Length || old[index] != value);
            var reveal = name == "dealer" && index < old.Length && old[index] == null && value != null;
            var local = Smooth(Math.Clamp((Progress - index * .055 - (name == "player" ? .1 : 0)) / .56, 0, 1));
            if (Progress < 1 && isNew && (value != null || actualBack))
            {
                var x = 679 * (1 - local) + (box.X + width / 2) * local;
                var centerY = 96 * (1 - local) + (box.Y + height / 2) * local - Math.Sin(local * Math.PI) * 32;
                drawing.PushOpacity(Math.Clamp(local * 4, 0, 1));
                drawing.PushTransform(new TranslateTransform(x - box.X - width / 2, centerY - box.Y - height / 2));
                drawing.PushTransform(new RotateTransform((index % 2 == 0 ? -13 : 13) * (1 - local), box.X + width / 2, box.Y + height / 2));
                if (reveal) drawing.PushTransform(new ScaleTransform(Math.Max(.04, Math.Abs(local * 2 - 1)), 1, box.X + width / 2, box.Y + height / 2));
                CasinoArt.Card(drawing, box, reveal && local < .5 ? null : value, actualBack || reveal && local < .5, held);
                if (reveal) drawing.Pop();
                drawing.Pop(); drawing.Pop(); drawing.Pop();
            }
            else CasinoArt.Card(drawing, box, value, actualBack, held);
            if (name == "player" && Frame.Game == CasinoGame.VideoPoker && Frame.Live)
            {
                heldCards.Add((box, index));
                CasinoArt.Text(drawing, held ? "Held" : (index + 1).ToString(CultureInfo.CurrentCulture), new Point(box.X + width / 2, y + height + 8), 11,
                    held ? CasinoArt.Gold : Muted, true, true);
            }
        }
    }
    private void Slots(DrawingContext drawing)
    {
        CasinoArt.Text(drawing, "Three reels", new Point(400, 28), 15, Ivory, true, true);
        drawing.DrawRoundedRectangle(CasinoArt.Ink("#241F19"), new Pen(CasinoArt.Ink("#9D8254"), 2), new Rect(97, 72, 606, 236), 18, 18);
        string[] symbols = ["Cherry", "Lemon", "Bell", "Bar", "Seven"];
        for (var reel = 0; reel < 3; reel++)
        {
            var box = new Rect(111 + reel * 198, 86, 182, 208);
            drawing.DrawRoundedRectangle(CasinoArt.Ink("#EEE7D6"), new Pen(CasinoArt.Ink("#4A4030"), 1), box, 8, 8);
            drawing.PushClip(new RectangleGeometry(box, 8, 8));
            var target = Frame.Reels is { Length: 3 } ? Math.Max(0, Array.IndexOf(symbols, Frame.Reels[reel])) : new[] { 0, 2, 4 }[reel];
            var local = Math.Clamp(Progress / (.68 + reel * .16), 0, 1);
            var offset = target + (Progress < 1 ? (1 - Math.Pow(1 - local, 4) - 1) * (25 + reel * 10) : 0);
            var nearest = (int)Math.Floor(offset);
            var fraction = offset - nearest;
            for (var step = -1; step <= 1; step++)
                CasinoArt.Symbol(drawing, symbols[((nearest + step) % 5 + 5) % 5], new Point(box.X + box.Width / 2, 188 + (step - fraction) * 184), 86);
            drawing.Pop();
            drawing.DrawLine(new Pen(CasinoArt.Ink("#28463519"), 1), new Point(box.Left + 8, 190), new Point(box.Right - 8, 190));
        }
        CasinoArt.Text(drawing, "Cherry ×5     Lemon ×8     Bell ×20     BAR ×50     Seven ×250", new Point(400, 328), 12, Muted, centered: true);
    }
    private void Roulette(DrawingContext drawing)
    {
        var order = Frame.Game == CasinoGame.AmericanRoulette ? new[] { 0, 28, 9, 26, 30, 11, 7, 20, 32, 17, 5, 22, 34, 15, 3, 24, 36, 13, 1, 37, 27, 10, 25, 29, 12, 8, 19, 31, 18, 6, 21, 33, 16, 4, 23, 35, 14, 2 } : WheelOrder;
        var center = new Point(294, 193);
        var index = Math.Max(0, Array.IndexOf(order, Frame.Wheel ?? 0));
        var rotation = -index * 360d / order.Length + (Progress < 1 ? 1440 * Math.Pow(1 - Progress, 4) : 0);
        drawing.DrawEllipse(CasinoArt.Ink("#282019"), new Pen(CasinoArt.Gold, 2), center, 156, 156);
        for (var pocket = 0; pocket < order.Length; pocket++)
        {
            var angle = pocket * 360d / order.Length + rotation;
            var half = 180d / order.Length;
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(center, true, true);
                context.LineTo(Polar(center, 146, angle - half), true, false);
                context.ArcTo(Polar(center, 146, angle + half), new Size(146, 146), 0, false, SweepDirection.Clockwise, true, false);
            }
            drawing.DrawGeometry(order[pocket] is 0 or 37 ? CasinoArt.Ink("#3E765C") : Reds.Contains(order[pocket]) ? CasinoArt.Red : CasinoArt.Ink("#242625"), new Pen(CasinoArt.Ink("#E0BC80"), .3), geometry);
            var at = Polar(center, 132, angle);
            drawing.PushTransform(new RotateTransform(angle, at.X, at.Y));
            CasinoArt.Text(drawing, order[pocket] == 37 ? "00" : order[pocket].ToString(CultureInfo.InvariantCulture), new Point(at.X, at.Y - 7), 10, Ivory, centered: true);
            drawing.Pop();
        }
        drawing.DrawEllipse(CasinoArt.Ink("#503D28"), new Pen(CasinoArt.Gold, 2), center, 105, 105);
        drawing.DrawEllipse(CasinoArt.Ink("#1C2420"), new Pen(CasinoArt.Ink("#927A50"), 1), center, 78, 78);
        for (var spoke = 0; spoke < 8; spoke++) drawing.DrawLine(new Pen(CasinoArt.Gold, 1.3), Polar(center, 12, spoke * 45 + rotation), Polar(center, 60, spoke * 45 + rotation));
        drawing.DrawEllipse(CasinoArt.Gold, null, center, 12, 12);
        var ball = Polar(center, 116, Progress < 1 ? -720 * Math.Pow(1 - Progress, 2) : 0);
        drawing.DrawEllipse(CasinoArt.Ink("#47000000"), null, new Point(ball.X + 1, ball.Y + 2), 5, 5);
        drawing.DrawEllipse(CasinoArt.Paper, null, ball, 5, 5);
        CasinoArt.Text(drawing, Frame.Game == CasinoGame.AmericanRoulette ? "Double zero" : "Single zero", new Point(596, 92), 13, Muted, centered: true);
        var result = Frame.Wheel == 37 ? "00" : Frame.Wheel?.ToString(CultureInfo.InvariantCulture) ?? "0";
        CasinoArt.Text(drawing, Progress < .9 ? "…" : result, new Point(596, 120), 76, Ivory, true, true, true);
        CasinoArt.Stack(drawing, new Point(576, 272), 4, 5);
        CasinoArt.Stack(drawing, new Point(612, 279), 6, 25);
    }
    private void Dice(DrawingContext drawing)
    {
        Felt(drawing);
        var count = Frame.Game == CasinoGame.Craps ? 2 : 3;
        var values = Frame.Dice is { Length: > 0 } ? Frame.Dice : Enumerable.Repeat(1, count).ToArray();
        for (var index = 0; index < count; index++)
        {
            var x = 400 - (count * 126 - 18) / 2 + index * 126;
            var y = 131 - Math.Abs(Math.Sin(Progress * Math.PI * (3 + index))) * (1 - Progress) * 65;
            drawing.PushTransform(new RotateTransform((1 - Progress) * (index % 2 == 0 ? 470 : -540), x + 54, y + 54));
            CasinoArt.Die(drawing, new Rect(x, y, 108, 108), Progress < .75 ? ((int)(Progress * 26) + index * 2) % 6 + 1 : values[index % values.Length]);
            drawing.Pop();
        }
        CasinoArt.Text(drawing, Frame.Live ? Frame.Detail : Frame.Net == null ? "Place your bet, then roll" : "Total " + values.Sum(), new Point(400, 285), 17, Ivory, true, true);
    }
    private void Keno(DrawingContext drawing)
    {
        Felt(drawing);
        CasinoArt.Text(drawing, "Twenty drawn · four picks", new Point(400, 18), 15, Ivory, true, true);
        var numbers = Frame.Draw is { Length: > 0 } ? Frame.Draw : Frame.Picks ?? [];
        if (numbers.Length == 0) CasinoArt.Text(drawing, "Choose four numbers from 1 to 80", new Point(400, 170), 20, Ivory, centered: true);
        for (var index = 0; index < numbers.Length; index++)
        {
            var local = Smooth(Math.Clamp((Progress - index * .025) / .4, 0, 1));
            var point = new Point(130 + index % 10 * 60, 147 + index / 10 * 70 + (1 - local) * 18);
            drawing.PushOpacity(local);
            var hit = Frame.Picks?.Contains(numbers[index]) == true;
            drawing.DrawEllipse(hit ? CasinoArt.Gold : CasinoArt.Ink("#254C3E"), new Pen(hit ? CasinoArt.Paper : CasinoArt.Ink("#648074"), 1), point, 24, 24);
            CasinoArt.Text(drawing, numbers[index].ToString(CultureInfo.InvariantCulture), new Point(point.X, point.Y - 12), 19, hit ? CasinoArt.Dark : Ivory, true, true);
            drawing.Pop();
        }
    }
    private void Result(DrawingContext drawing)
    {
        if (Frame.Net is not { } net) return;
        drawing.PushOpacity(Math.Clamp((Progress - .7) / .3, 0, 1));
        var text = net > 0 ? "+" + net.ToString("#,0.##", CultureInfo.CurrentCulture) + " chips" : net < 0 ? net.ToString("#,0.##", CultureInfo.CurrentCulture) + " chips" : "Stake returned";
        CasinoArt.Text(drawing, text, new Point(400, 367), 21, net > 0 ? CasinoArt.Gold : Ivory, true, true);
        drawing.Pop();
        if (net > 0 && Progress is > .65 and < 1)
        {
            var local = (Progress - .65) / .35;
            for (var i = 0; i < 10; i++)
            {
                var angle = i * Math.PI * 2 / 10;
                var x = 400 + Math.Cos(angle) * local * 210;
                var y = 340 + Math.Sin(angle) * local * 70 - Math.Sin(local * Math.PI) * 38;
                drawing.PushOpacity(1 - local);
                CasinoArt.Chip(drawing, new Point(x, y), 7, 25);
                drawing.Pop();
            }
        }
    }
    private static void FlyingChips(DrawingContext drawing, Point from, Point to, double progress)
    {
        for (var index = 0; index < 4; index++)
        {
            var local = Smooth(Math.Clamp((progress - index * .08) / .65, 0, 1));
            if (local is <= 0 or >= 1) continue;
            CasinoArt.Chip(drawing, new Point(from.X + (to.X - from.X) * local, from.Y + (to.Y - from.Y) * local - Math.Sin(local * Math.PI) * 72), 12, 25);
        }
    }
    private static Point Polar(Point center, double radius, double degrees) => new(center.X + Math.Sin(degrees * Math.PI / 180) * radius, center.Y - Math.Cos(degrees * Math.PI / 180) * radius);
    private static double Smooth(double value) => 1 - Math.Pow(1 - value, 3);
}
