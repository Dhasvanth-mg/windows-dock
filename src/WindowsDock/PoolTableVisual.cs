using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;

namespace WindowsDock;

internal sealed class PoolTableVisual : FrameworkElement
{
    private const double Pad = 40;
    private readonly Func<PoolGame> game;
    private readonly Func<bool> canPlay;
    private PoolGame? observed;
    private readonly DrawingGroup table;
    private static readonly DrawingGroup[] balls = Enumerable.Range(0, 16).Select(BallArt).ToArray();
    private static readonly Brush ivory = Ink("#EEE8D9"), gold = Ink("#CEB475"), faint = Ink("#91A895"), error = Ink("#D76B64");
    private readonly List<(PoolBall Ball, double At)> dropping = [];
    private readonly List<PoolPoint> trail = [];
    private PoolGuide? guide;
    private PoolPoint mouse = new(200, 200), strikeOrigin;
    private double angle, power = .5, strikeAngle, strikeAt = -10, lastMotion = -10, winAt = -10;
    private bool subscribed, mouseInside;
    private long frameAt;
    private double accumulator;
    internal static int ActiveFrameSubscriptions;
    internal bool ShowGuide { get; set; } = true;
    internal bool Motion { get; set; } = true;
    internal double Angle { get => angle; set { angle = value; guide = null; InvalidateVisual(); } }
    internal double Power { get => power; set { power = Math.Clamp(value, .05, 1); guide = null; InvalidateVisual(); } }
    internal event Action<double>? AimChanged;
    internal event Action<int>? PowerChanged;
    internal event Action<PoolPoint>? PlaceRequested;
    internal event Action? ShootRequested;
    internal event Action<Key>? KeyPressed;
    internal event Action? ShotFinished;
    internal bool RunningFrames => subscribed;
    private static double Now => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
    private bool Animate => Motion && SystemParameters.ClientAreaAnimation && !SystemParameters.HighContrast;
    internal PoolTableVisual(Func<PoolGame> game, Func<bool> canPlay)
    {
        this.game = game; this.canPlay = canPlay; Width = 880; Height = 480; Focusable = true;
        SnapsToDevicePixels = true; table = TableArt();
        AutomationProperties.SetName(this, "Pool table. Mouse aims. Scroll wheel changes shot power. Space shoots. G toggles the projection guide.");
        Loaded += (_, _) => { Refresh(); Focus(); };
        Unloaded += (_, _) => { StopFrames(); Observe(null); dropping.Clear(); trail.Clear(); };
        IsVisibleChanged += (_, _) => { if (!IsVisible) { StopFrames(); dropping.Clear(); trail.Clear(); } else Refresh(); };
        IsHitTestVisibleChanged += (_, _) => { if (!IsHitTestVisible) StopFrames(); else if (IsVisible) Refresh(); };
    }
    private void Observe(PoolGame? current)
    {
        if (ReferenceEquals(current, observed)) return;
        if (observed != null) observed.Pocketed -= CaptureDrop;
        observed = current; if (current != null) current.Pocketed += CaptureDrop;
    }
    internal void Refresh()
    {
        Observe(game()); guide = null; InvalidateVisual();
        if (IsVisible && IsHitTestVisible && (game().State.Moving || dropping.Count > 0 || Now - strikeAt < .2 || Now - winAt < 1)) StartFrames();
    }
    internal void Strike(PoolPoint origin, double direction)
    {
        trail.Clear(); strikeOrigin = origin; strikeAngle = direction; strikeAt = Now; Refresh();
    }
    internal void Celebrate() { if (Animate) winAt = Now; Refresh(); }
    internal void ResetPresentation() { dropping.Clear(); trail.Clear(); strikeAt = winAt = lastMotion = -10; Refresh(); }
    private void CaptureDrop(PoolBall ball)
    {
        if (IsVisible && IsHitTestVisible && Animate) { dropping.Add((ball, Now)); StartFrames(); }
    }
    private void StartFrames()
    {
        if (subscribed) return; subscribed = true; frameAt = Stopwatch.GetTimestamp(); accumulator = 0;
        Interlocked.Increment(ref ActiveFrameSubscriptions); CompositionTarget.Rendering += Frame;
    }
    private void StopFrames()
    {
        if (!subscribed) return; subscribed = false; CompositionTarget.Rendering -= Frame; Interlocked.Decrement(ref ActiveFrameSubscriptions);
    }
    private void Frame(object? sender, EventArgs args)
    {
        if (!IsVisible || !IsHitTestVisible) { StopFrames(); return; }
        var current = game(); Observe(current);
        var at = Stopwatch.GetTimestamp(); accumulator += Math.Min(.05, (at - frameAt) / (double)Stopwatch.Frequency); frameAt = at;
        var moving = current.State.Moving;
        if (moving)
        {
            if (!Animate) current.Settle();
            else while (accumulator >= PoolGame.FixedStep && current.State.Moving) { current.Step(); accumulator -= PoolGame.FixedStep; }
            lastMotion = Now;
            if (!current.Cue.Pocketed && (trail.Count == 0 || (trail[^1] - current.Cue.Position).Length > 2))
            { trail.Add(current.Cue.Position); if (trail.Count > 30) trail.RemoveAt(0); }
            if (!current.State.Moving) { guide = null; ShotFinished?.Invoke(); }
        }
        dropping.RemoveAll(drop => Now - drop.At >= .42);
        InvalidateVisual();
        if (!Animate && !current.State.Moving) { StopFrames(); return; }
        if (!current.State.Moving && dropping.Count == 0 && Now - strikeAt >= .2 && Now - lastMotion >= .4 && Now - winAt >= 1) StopFrames();
    }
    protected override HitTestResult? HitTestCore(PointHitTestParameters hit) => new Rect(0, 0, Width, Height).Contains(hit.HitPoint) ? new PointHitTestResult(this, hit.HitPoint) : null;
    protected override void OnMouseMove(MouseEventArgs args)
    {
        var point = args.GetPosition(this); mouse = new(point.X - Pad, point.Y - Pad); mouseInside = true;
        if (canPlay() && !game().State.BallInHand)
        { var cue = game().Cue.Position; AimChanged?.Invoke(Math.Atan2(mouse.Y - cue.Y, mouse.X - cue.X)); }
        Cursor = canPlay() ? Cursors.Cross : Cursors.Arrow; InvalidateVisual(); base.OnMouseMove(args);
    }
    protected override void OnMouseLeave(MouseEventArgs args) { mouseInside = false; InvalidateVisual(); base.OnMouseLeave(args); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs args)
    {
        var point = args.GetPosition(this); mouse = new(point.X - Pad, point.Y - Pad);
        Focus(); if (canPlay()) { if (game().State.BallInHand) PlaceRequested?.Invoke(mouse); else { var cue = game().Cue.Position; AimChanged?.Invoke(Math.Atan2(mouse.Y - cue.Y, mouse.X - cue.X)); ShootRequested?.Invoke(); } }
        args.Handled = true; base.OnMouseLeftButtonDown(args);
    }
    protected override void OnPreviewMouseWheel(MouseWheelEventArgs args)
    { if (canPlay()) PowerChanged?.Invoke(args.Delta); args.Handled = true; }
    protected override void OnKeyDown(KeyEventArgs args)
    {
        if (args.Key is Key.Space or Key.Enter or Key.Up or Key.Down or Key.Left or Key.Right or Key.G or Key.R or Key.Add or Key.Subtract)
        { if (!args.IsRepeat || args.Key is Key.Up or Key.Down or Key.Left or Key.Right) KeyPressed?.Invoke(args.Key); args.Handled = true; }
        base.OnKeyDown(args);
    }
    protected override void OnRender(DrawingContext drawing)
    {
        drawing.PushClip(new RectangleGeometry(new Rect(0, 0, Width, Height)));
        drawing.DrawDrawing(table); var current = game();
        var moving = current.State.Moving;
        drawing.PushClip(new RectangleGeometry(new Rect(Pad - 5, Pad - 5, PoolGame.Width + 10, PoolGame.Height + 10), 13, 13));
        if (ShowGuide && trail.Count > 1 && Now - lastMotion < .4)
        {
            var fade = Math.Max(0, 1 - (Now - lastMotion) / .4);
            for (var index = 1; index < trail.Count; index++) { drawing.PushOpacity(fade * index / trail.Count * .32); drawing.DrawLine(new Pen(ivory, 1.5), At(trail[index - 1]), At(trail[index])); drawing.Pop(); }
        }
        if (!moving && current.State.Winner == null && !current.State.BallInHand && ShowGuide && canPlay())
        {
            guide ??= current.Project(angle, power);
            foreach (var line in guide.Lines)
            {
                var pen = new Pen(line.Kind == 1 ? gold : ivory, line.Kind == 0 ? 1.3 : 1) { DashStyle = line.Kind == 0 ? new DashStyle([2, 5], 0) : new DashStyle([5, 5], 0) };
                drawing.PushOpacity(line.Kind == 0 ? .52 : .4); drawing.DrawLine(pen, At(line.From), At(line.To)); drawing.Pop();
            }
            if (guide.Ghost is { } ghost) drawing.DrawEllipse(Ink("#15FFFFFF"), new Pen(guide.Legal ? ivory : error, 1.3), At(ghost), PoolGame.Radius, PoolGame.Radius);
        }
        foreach (var ball in current.State.Balls.Where(ball => !ball.Pocketed && (ball.Id != 0 || !current.State.BallInHand))) DrawBall(drawing, ball, At(ball.Position), 1);
        foreach (var drop in dropping)
        {
            var progress = Math.Clamp((Now - drop.At) / .42, 0, 1); var pocket = PoolGame.Pockets.MinBy(point => (point - drop.Ball.Position).LengthSquared);
            var point = drop.Ball.Position + (pocket - drop.Ball.Position) * progress;
            drawing.PushOpacity(1 - progress); DrawBall(drawing, drop.Ball, At(point), 1 - progress * .8); drawing.Pop();
        }
        if (current.State.BallInHand && mouseInside && canPlay())
        {
            drawing.PushOpacity(.65); DrawBall(drawing, current.Cue, At(mouse), 1); drawing.Pop();
            drawing.DrawEllipse(null, new Pen(current.CanPlace(mouse) ? Ink("#93CFA2") : error, 1.5), At(mouse), PoolGame.Radius + 3, PoolGame.Radius + 3);
        }
        drawing.Pop();
        if (!moving && canPlay() && !current.State.BallInHand && current.State.Winner == null) DrawCue(drawing, current.Cue.Position, angle, 15 + power * 20, 1);
        else if (Animate && Now - strikeAt < .2) DrawCue(drawing, strikeOrigin, strikeAngle, 23 - Math.Sin((Now - strikeAt) / .2 * Math.PI) * 19, 1 - (Now - strikeAt) / .2);
        CasinoArt.Text(drawing, "8-ball", new Point(440, 18), 10, faint, centered: true);
        CasinoArt.Text(drawing, moving ? "Balls in motion" : current.State.BallInHand ? "Place the cue ball" : "Scroll to set power", new Point(440, 449), 9, faint, centered: true);
        if (Animate && Now - winAt < 1)
        { drawing.PushOpacity(Math.Sin((Now - winAt) * Math.PI) * .7); drawing.DrawRoundedRectangle(null, new Pen(gold, 2), new Rect(12, 12, 856, 456), 25, 25); drawing.Pop(); }
        drawing.Pop();
    }
    private static Point At(PoolPoint point) => new(point.X + Pad, point.Y + Pad);
    private static Brush Ink(string value) => CasinoArt.Ink(value);
    private static void DrawBall(DrawingContext drawing, PoolBall ball, Point point, double scale)
    {
        drawing.DrawEllipse(Ink("#50000000"), null, new Point(point.X + 1, point.Y + 3), 10 * scale, 9 * scale);
        drawing.PushTransform(new TranslateTransform(point.X, point.Y)); drawing.PushTransform(new ScaleTransform(scale, scale));
        drawing.PushTransform(new RotateTransform((ball.Roll % (Math.PI * 2)) * 35)); drawing.DrawDrawing(balls[ball.Id]); drawing.Pop(); drawing.Pop(); drawing.Pop();
    }
    private static void DrawCue(DrawingContext drawing, PoolPoint cue, double angle, double gap, double opacity)
    {
        var direction = new PoolPoint(Math.Cos(angle), Math.Sin(angle));
        var tip = cue - direction * (PoolGame.Radius + gap); var butt = tip - direction * 135;
        drawing.PushOpacity(Math.Clamp(opacity, 0, 1));
        drawing.DrawLine(new Pen(Ink("#60000000"), 6), At(butt + new PoolPoint(1, 3)), At(tip + new PoolPoint(1, 3)));
        drawing.DrawLine(new Pen(Ink("#A58052"), 4), At(butt), At(tip));
        drawing.DrawLine(new Pen(Ink("#DDD0B0"), 2.8), At(tip - direction * 57), At(tip));
        drawing.DrawLine(new Pen(Ink("#556A7A"), 3.4), At(tip - direction * 3), At(tip)); drawing.Pop();
    }
    private static DrawingGroup BallArt(int id)
    {
        var colors = new[] { "#EAE4D5", "#D2A73D", "#476EA3", "#B74B40", "#7E5C96", "#D58B45", "#488265", "#7F4546", "#242423" };
        var drawing = new DrawingGroup();
        using (var context = drawing.Open())
        {
            var color = (Color)ColorConverter.ConvertFromString(colors[id > 8 ? id - 8 : id]);
            var fill = new RadialGradientBrush(Color.FromRgb((byte)Math.Min(255, color.R + 45), (byte)Math.Min(255, color.G + 45), (byte)Math.Min(255, color.B + 45)), color)
                { GradientOrigin = new Point(.3, .23), Center = new Point(.45, .4), RadiusX = .7, RadiusY = .7 };
            context.DrawEllipse(id > 8 ? Ink("#E4E0D7") : fill, new Pen(Ink("#90000000"), .8), new Point(), 9, 9);
            if (id > 8) { context.PushClip(new EllipseGeometry(new Point(), 9, 9)); context.DrawRectangle(fill, null, new Rect(-10, -4, 20, 8)); context.Pop(); }
            if (id > 0) { context.DrawEllipse(Ink("#F1EEE5"), null, new Point(), 4.4, 4.4); CasinoArt.Text(context, id.ToString(CultureInfo.InvariantCulture), new Point(0, -4.8), 7, Ink("#20201D"), true, true); }
            context.DrawEllipse(Ink("#55FFFFFF"), null, new Point(-3.3, -4), 2.4, 1.2);
        }
        drawing.Freeze(); return drawing;
    }
    private static DrawingGroup TableArt()
    {
        var drawing = new DrawingGroup();
        using (var context = drawing.Open())
        {
            context.DrawRoundedRectangle(Ink("#1C1914"), new Pen(Ink("#514735"), 1), new Rect(5, 5, 870, 470), 29, 29);
            context.DrawRoundedRectangle(Ink("#3C3427"), new Pen(Ink("#88704B"), 1), new Rect(12, 12, 856, 456), 25, 25);
            var felt = new RadialGradientBrush(Color.FromRgb(34, 83, 62), Color.FromRgb(17, 47, 37)); felt.Freeze();
            context.DrawRoundedRectangle(felt, new Pen(Ink("#122B22"), 9), new Rect(Pad, Pad, 800, 400), 13, 13);
            context.PushClip(new RectangleGeometry(new Rect(Pad, Pad, 800, 400), 13, 13));
            for (var y = 48; y < 440; y += 14) for (var x = 48; x < 840; x += 19) context.DrawEllipse(Ink("#09E4E7CD"), null, new Point(x, y), .5, .5);
            context.Pop();
            foreach (var pocket in PoolGame.Pockets)
            { context.DrawEllipse(Ink("#9A7650"), null, At(pocket), 22, 22); context.DrawEllipse(Ink("#090B09"), new Pen(Ink("#111C14"), 3), At(pocket), 19, 19); }
            foreach (var x in new[] { 140d, 240, 340, 540, 640, 740 })
                foreach (var y in new[] { 24d, 456d }) context.DrawEllipse(Ink("#BCA77A"), null, new Point(x, y), 1.8, 1.8);
            context.DrawLine(new Pen(Ink("#1853A783"), 1), new Point(240, 63), new Point(240, 417));
        }
        drawing.Freeze(); return drawing;
    }
}
