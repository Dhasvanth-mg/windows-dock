using System.Globalization;
using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Media;

namespace WindowsDock;

internal static class CasinoArt
{
    private static readonly ConcurrentDictionary<string, Brush> Brushes = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<(int? Value, bool Back, bool Held), DrawingGroup> CardDrawings = new();
    private static readonly Typeface Normal = new("Segoe UI Variable Text, Segoe UI"), Bold = new(new FontFamily("Segoe UI Variable Text, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Typeface CardNormal = new("Georgia"), CardBold = new(new FontFamily("Georgia"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    internal static readonly Brush Paper = Ink("#F5EEDF"), Red = Ink("#AE3F47"), Dark = Ink("#272724"), Gold = Ink("#D7B777");
    internal static Brush Ink(string hex) => Brushes.GetOrAdd(hex, static hex => {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    });
    internal static void Text(DrawingContext drawing, string text, Point point, double size, Brush brush,
        bool strong = false, bool centered = false, bool serif = false)
    {
        var formatted = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            serif ? strong ? CardBold : CardNormal : strong ? Bold : Normal, size, brush, 1);
        drawing.DrawText(formatted, new Point(centered ? point.X - formatted.Width / 2 : point.X, point.Y));
    }
    internal static void Card(DrawingContext drawing, Rect box, int? value, bool back = false, bool held = false)
    {
        var card = CardDrawings.GetOrAdd((value.HasValue ? Math.Abs(value.Value % 52) : null, back, held), static key =>
        {
            var group = new DrawingGroup();
            using (var context = group.Open()) DrawCard(context, new Rect(0, 0, 70, 96), key.Value, key.Back, key.Held);
            group.Freeze();
            return group;
        });
        drawing.PushTransform(new TranslateTransform(box.X, box.Y));
        drawing.PushTransform(new ScaleTransform(box.Width / 70, box.Height / 96));
        drawing.DrawDrawing(card);
        drawing.Pop(); drawing.Pop();
    }
    private static void DrawCard(DrawingContext drawing, Rect box, int? value, bool back, bool held)
    {
        var radius = Math.Min(7, box.Width / 9);
        drawing.DrawRoundedRectangle(Ink("#35000000"), null, new Rect(box.X + 1, box.Y + 4, box.Width, box.Height), radius, radius);
        if (!value.HasValue && !back)
        {
            drawing.DrawRoundedRectangle(Ink("#08FFFFFF"), new Pen(Ink("#26FFFFFF"), 1), box, radius, radius);
            Text(drawing, "♠", new Point(box.X + box.Width / 2, box.Y + box.Height / 2 - 12), 24, Ink("#20FFFFFF"), centered: true);
            return;
        }
        drawing.DrawRoundedRectangle(back ? Ink("#713C3F") : Paper, new Pen(held ? Gold : Ink("#48000000"), held ? 2.2 : .6), box, radius, radius);
        if (back)
        {
            var inner = new Rect(box.X + 5, box.Y + 5, box.Width - 10, box.Height - 10);
            drawing.PushClip(new RectangleGeometry(inner, 3, 3));
            for (var x = inner.Left - inner.Height; x < inner.Right; x += 10)
                drawing.DrawLine(new Pen(Ink("#30F5EEDF"), .7), new Point(x, inner.Top), new Point(x + inner.Height, inner.Bottom));
            drawing.Pop();
            drawing.DrawRoundedRectangle(null, new Pen(Ink("#90EADBB9"), .8), inner, 3, 3);
            Text(drawing, "♠", new Point(box.X + box.Width / 2, box.Y + box.Height / 2 - box.Width * .26), box.Width * .45, Paper, centered: true);
            return;
        }
        var card = Math.Abs(value!.Value % 52);
        var rank = card % 13;
        var suit = "♠♥♣♦"[card / 13].ToString();
        var ink = card / 13 is 1 or 3 ? Red : Dark;
        var names = new[] { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
        var unit = box.Width / 70;
        Text(drawing, names[rank], new Point(box.X + 5 * unit, box.Y + 3 * unit), 15 * unit, ink, true, serif: true);
        Text(drawing, suit, new Point(box.X + 5 * unit, box.Y + 20 * unit), 12 * unit, ink);
        drawing.PushTransform(new RotateTransform(180, box.X + box.Width / 2, box.Y + box.Height / 2));
        Text(drawing, names[rank], new Point(box.X + 5 * unit, box.Y + 3 * unit), 15 * unit, ink, true, serif: true);
        Text(drawing, suit, new Point(box.X + 5 * unit, box.Y + 20 * unit), 12 * unit, ink);
        drawing.Pop();
        if (rank is 0 or >= 10)
        {
            if (rank >= 10)
            {
                var center = new Point(box.X + box.Width / 2, box.Y + box.Height / 2);
                var geometry = new StreamGeometry();
                using (var context = geometry.Open())
                {
                    context.BeginFigure(new Point(center.X, center.Y - 24 * unit), true, true);
                    context.LineTo(new Point(center.X + 15 * unit, center.Y), true, false);
                    context.LineTo(new Point(center.X, center.Y + 24 * unit), true, false);
                    context.LineTo(new Point(center.X - 15 * unit, center.Y), true, false);
                }
                drawing.DrawGeometry(Ink("#16A77D3A"), new Pen(ink, .8 * unit), geometry);
            }
            Text(drawing, suit, new Point(box.X + box.Width / 2, box.Y + box.Height / 2 - 19 * unit), 34 * unit, ink, centered: true);
            return;
        }
        var count = rank + 1;
        Point[] pips = count switch
        {
            2 => [new(.5, .27), new(.5, .73)],
            3 => [new(.5, .25), new(.5, .5), new(.5, .75)],
            4 => [new(.32, .27), new(.68, .27), new(.32, .73), new(.68, .73)],
            5 => [new(.32, .27), new(.68, .27), new(.5, .5), new(.32, .73), new(.68, .73)],
            _ => Enumerable.Range(0, 6).Select(index => new Point(index % 2 == 0 ? .32 : .68, .24 + index / 2 * .26))
                .Concat(count >= 7 ? new[] { new Point(.5, .37) } : [])
                .Concat(count >= 8 ? new[] { new Point(.5, .63) } : [])
                .Concat(count >= 9 ? new[] { new Point(.5, .24) } : [])
                .Concat(count >= 10 ? new[] { new Point(.5, .76) } : []).ToArray()
        };
        foreach (var pip in pips) Text(drawing, suit, new Point(box.X + box.Width * pip.X, box.Y + box.Height * pip.Y - 9 * unit),
            count > 8 ? 15 * unit : 17 * unit, ink, centered: true);
    }

    internal static void Chip(DrawingContext drawing, Point center, double radius, decimal value = 0, Brush? fill = null)
    {
        fill ??= value switch { <= 5 => Ink("#A7554D"), <= 10 => Ink("#50877D"), <= 25 => Gold, <= 50 => Ink("#6E8B5C"), _ => Paper };
        drawing.DrawEllipse(Ink("#44000000"), null, new Point(center.X, center.Y + 3), radius, radius);
        drawing.DrawEllipse(fill, new Pen(Ink("#88000000"), 1), center, radius, radius);
        for (var i = 0; i < 8; i++)
        {
            drawing.PushTransform(new RotateTransform(i * 45, center.X, center.Y));
            drawing.DrawRectangle(Ink("#B8F8F2E3"), null, new Rect(center.X - radius * .11, center.Y - radius, radius * .22, radius * .21));
            drawing.Pop();
        }
        drawing.DrawEllipse(null, new Pen(Ink("#60000000"), Math.Max(.5, radius / 22)), center, radius * .69, radius * .69);
        if (value > 0) Text(drawing, value.ToString("0", CultureInfo.CurrentCulture), new Point(center.X, center.Y - radius * .34),
            radius * .54, Dark, true, true);
    }
    internal static void Stack(DrawingContext drawing, Point at, int count, decimal value = 25)
    { for (var i = 0; i < Math.Min(7, count); i++) Chip(drawing, new Point(at.X, at.Y - i * 4), 15, value); }

    internal static void Die(DrawingContext drawing, Rect box, int number)
    {
        drawing.DrawRoundedRectangle(Ink("#42000000"), null, new Rect(box.X + 2, box.Y + 6, box.Width, box.Height), 15, 15);
        drawing.DrawRoundedRectangle(Paper, new Pen(Ink("#B1A38E"), 1), box, 14, 14);
        Point[] dots = number switch
        {
            1 => [new(.5, .5)], 2 => [new(.28, .28), new(.72, .72)],
            3 => [new(.28, .28), new(.5, .5), new(.72, .72)],
            4 => [new(.28, .28), new(.72, .28), new(.28, .72), new(.72, .72)],
            5 => [new(.28, .28), new(.72, .28), new(.5, .5), new(.28, .72), new(.72, .72)],
            _ => [new(.28, .25), new(.72, .25), new(.28, .5), new(.72, .5), new(.28, .75), new(.72, .75)]
        };
        foreach (var dot in dots) drawing.DrawEllipse(Red, null, new Point(box.X + dot.X * box.Width, box.Y + dot.Y * box.Height), box.Width * .065, box.Width * .065);
    }

    internal static void Symbol(DrawingContext drawing, string symbol, Point center, double size)
    {
        if (symbol == "Cherry")
        {
            drawing.DrawLine(new Pen(Ink("#476A3D"), size * .06), new Point(center.X - size * .18, center.Y), new Point(center.X, center.Y - size * .48));
            drawing.DrawLine(new Pen(Ink("#476A3D"), size * .06), new Point(center.X + size * .21, center.Y + size * .1), new Point(center.X, center.Y - size * .48));
            drawing.DrawEllipse(Ink("#A93F4D"), new Pen(Red, 1), new Point(center.X - size * .2, center.Y + size * .14), size * .24, size * .26);
            drawing.DrawEllipse(Ink("#C95958"), new Pen(Red, 1), new Point(center.X + size * .2, center.Y + size * .24), size * .24, size * .26);
            drawing.DrawEllipse(Ink("#95AC71"), null, new Point(center.X + size * .14, center.Y - size * .4), size * .19, size * .07);
            drawing.DrawEllipse(Ink("#65FFFFFF"), null, new Point(center.X - size * .25, center.Y + size * .06), size * .055, size * .08);
            return;
        }
        if (symbol == "Lemon")
        {
            drawing.PushTransform(new RotateTransform(-25, center.X, center.Y));
            drawing.DrawEllipse(Ink("#D8B448"), new Pen(Ink("#A08437"), 1), center, size * .42, size * .29);
            drawing.DrawEllipse(Ink("#F0CD68"), null, new Point(center.X - size * .06, center.Y - size * .06), size * .3, size * .13);
            drawing.Pop();
            return;
        }
        if (symbol == "Bell")
        {
            drawing.DrawEllipse(Gold, null, new Point(center.X, center.Y - size * .39), size * .1, size * .1);
            var geometry = Geometry.Parse(FormattableString.Invariant($"M {center.X - size * .4},{center.Y + size * .3} Q {center.X - size * .28},{center.Y + size * .1} {center.X - size * .26},{center.Y - size * .2} Q {center.X},{center.Y - size * .65} {center.X + size * .26},{center.Y - size * .2} Q {center.X + size * .28},{center.Y + size * .1} {center.X + size * .4},{center.Y + size * .3} Z"));
            drawing.DrawGeometry(Gold, new Pen(Ink("#9B7A3D"), 1.5), geometry);
            drawing.DrawEllipse(Gold, null, new Point(center.X, center.Y + size * .35), size * .12, size * .1);
            return;
        }
        if (symbol == "Bar") drawing.DrawRoundedRectangle(Dark, null, new Rect(center.X - size * .47, center.Y - size * .24, size * .94, size * .48), 5, 5);
        Text(drawing, symbol == "Seven" ? "7" : "BAR", new Point(center.X, center.Y - size * .45), symbol == "Seven" ? size : size * .38,
            symbol == "Seven" ? Red : Paper, true, true, symbol == "Seven");
    }
}

internal sealed class CasinoCardVisual(int? card, bool back) : FrameworkElement
{
    protected override void OnRender(DrawingContext drawing) => CasinoArt.Card(drawing, new Rect(0, 0, ActualWidth, ActualHeight), card, back);
}

internal sealed class CasinoChipVisual(decimal value) : FrameworkElement
{
    protected override void OnRender(DrawingContext drawing) => CasinoArt.Chip(drawing, new Point(ActualWidth / 2, ActualHeight / 2 - 2), Math.Min(ActualWidth, ActualHeight) / 2 - 3, value);
}
