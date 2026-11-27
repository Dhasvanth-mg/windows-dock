using System.Windows;
using System.Windows.Media;

namespace WindowsDock;

internal sealed class CasinoPoster(CasinoGame game, string variation = "") : FrameworkElement
{
    protected override void OnRender(DrawingContext drawing)
    {
        drawing.PushClip(new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight)));
        drawing.PushTransform(new TranslateTransform((ActualWidth - 310) / 2, 0));
        if (variation == "tournament")
        {
            drawing.DrawEllipse(CasinoArt.Ink("#48000000"), null, new Point(157, 121), 57, 6);
            drawing.DrawGeometry(null, new Pen(CasinoArt.Gold, 7), Geometry.Parse("M 120,38 C 73,30 90,83 129,78 M 190,38 C 237,30 220,83 181,78"));
            drawing.DrawGeometry(CasinoArt.Gold, new Pen(CasinoArt.Ink("#A0854F"), 1), Geometry.Parse("M 117,24 L 193,24 L 187,67 Q 180,88 162,90 L 162,108 L 184,108 L 189,119 L 121,119 L 126,108 L 148,108 L 148,90 Q 130,88 123,67 Z"));
            CasinoArt.Text(drawing, "♠", new Point(155, 37), 33, CasinoArt.Ink("#795D30"), centered: true);
            CasinoArt.Stack(drawing, new Point(248, 116), 6);
        }
        else if (game == CasinoGame.Slots)
        {
            for (var index = 0; index < 3; index++)
            {
                drawing.DrawRoundedRectangle(CasinoArt.Ink("#EBE4D4"), new Pen(CasinoArt.Gold, 1), new Rect(50 + index * 70, 21, 64, 89), 8, 8);
                CasinoArt.Symbol(drawing, new[] { "Cherry", "Bell", "Seven" }[index], new Point(82 + index * 70, 63), 43);
            }
        }
        else if (game is CasinoGame.Craps or CasinoGame.SicBo)
        {
            drawing.PushTransform(new RotateTransform(-13, 127, 74));
            CasinoArt.Die(drawing, new Rect(77, 30, 77, 77), 5);
            drawing.Pop();
            drawing.PushTransform(new RotateTransform(13, 187, 78));
            CasinoArt.Die(drawing, new Rect(159, 40, 65, 65), game == CasinoGame.SicBo ? 3 : 2);
            drawing.Pop();
            if (game == CasinoGame.SicBo) CasinoArt.Die(drawing, new Rect(216, 78, 42, 42), 6);
        }
        else if (game is CasinoGame.EuropeanRoulette or CasinoGame.AmericanRoulette)
        {
            var center = new Point(151, 67);
            drawing.DrawEllipse(CasinoArt.Ink("#58432B"), new Pen(CasinoArt.Gold, 2), center, 61, 61);
            drawing.DrawEllipse(CasinoArt.Red, null, center, 54, 54);
            for (var index = 0; index < 18; index++)
            {
                var a = index * Math.PI / 9;
                var at = new Point(center.X + Math.Sin(a) * 45, center.Y + Math.Cos(a) * 45);
                drawing.PushTransform(new RotateTransform(-index * 20, at.X, at.Y));
                drawing.DrawRectangle(CasinoArt.Dark, null, new Rect(at.X - 4, at.Y - 7, 8, 14));
                drawing.Pop();
            }
            drawing.DrawEllipse(CasinoArt.Ink("#1A2D22"), new Pen(CasinoArt.Gold, 1), center, 33, 33);
            drawing.DrawLine(new Pen(CasinoArt.Gold, 2), new Point(128, 67), new Point(174, 67));
            drawing.DrawLine(new Pen(CasinoArt.Gold, 2), new Point(151, 44), new Point(151, 90));
            drawing.DrawEllipse(CasinoArt.Paper, null, new Point(151, 18), 4, 4);
            CasinoArt.Stack(drawing, new Point(237, 110), 4);
        }
        else if (game == CasinoGame.Keno)
        {
            for (var index = 0; index < 8; index++)
            {
                var center = new Point(78 + index % 4 * 52, 39 + index / 4 * 51);
                drawing.DrawEllipse(index is 1 or 6 ? CasinoArt.Gold : CasinoArt.Ink("#274638"), new Pen(CasinoArt.Ink("#638166"), 1), center, 21, 21);
                CasinoArt.Text(drawing, new[] { "7", "21", "40", "66", "12", "34", "52", "79" }[index], new Point(center.X, center.Y - 10), 17,
                    index is 1 or 6 ? CasinoArt.Dark : CasinoArt.Paper, true, true);
            }
        }
        else if (game == CasinoGame.Baccarat)
        {
            for (var index = 0; index < 2; index++)
            {
                CasinoArt.Card(drawing, new Rect(54 + index * 26, 23 + index * 7, 51, 70), new[] { 7, 13 }[index]);
                CasinoArt.Card(drawing, new Rect(177 + index * 26, 23 + index * 7, 51, 70), new[] { 20, 26 }[index]);
            }
            CasinoArt.Text(drawing, "Player", new Point(103, 107), 11, CasinoArt.Paper, centered: true);
            CasinoArt.Text(drawing, "Banker", new Point(225, 107), 11, CasinoArt.Paper, centered: true);
        }
        else
        {
            var count = game == CasinoGame.VideoPoker ? 5 : game == CasinoGame.Blackjack ? 2 : 3;
            for (var index = 0; index < count; index++)
            {
                var x = 155 + (index - (count - 1) / 2d) * (count == 5 ? 36 : 46);
                var angle = (index - (count - 1) / 2d) * 12;
                drawing.PushTransform(new RotateTransform(angle, x, 121));
                CasinoArt.Card(drawing, new Rect(x - 31, 21, 62, 87), new[] { 12, 13, 11, 23, 25 }[index]);
                drawing.Pop();
            }
            CasinoArt.Stack(drawing, new Point(238, 113), variation == "tournament" ? 7 : 4, 25);
            CasinoArt.Stack(drawing, new Point(264, 120), 3, 5);
            if (variation == "review") CasinoArt.Text(drawing, "↶", new Point(61, 55), 42, CasinoArt.Gold, true);
            if (variation == "practice") CasinoArt.Text(drawing, "♣", new Point(52, 74), 33, CasinoArt.Gold);
        }
        drawing.Pop(); drawing.Pop();
    }
}
