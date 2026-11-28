using System.Text.Json.Serialization;

namespace WindowsDock;

internal readonly record struct PoolPoint(double X, double Y)
{
    internal double LengthSquared => X * X + Y * Y;
    internal double Length => Math.Sqrt(LengthSquared);
    internal PoolPoint Unit => Length > 0.00001 ? this / Length : new(1, 0);
    internal double Dot(PoolPoint other) => X * other.X + Y * other.Y;
    public static PoolPoint operator +(PoolPoint a, PoolPoint b) => new(a.X + b.X, a.Y + b.Y);
    public static PoolPoint operator -(PoolPoint a, PoolPoint b) => new(a.X - b.X, a.Y - b.Y);
    public static PoolPoint operator *(PoolPoint a, double b) => new(a.X * b, a.Y * b);
    public static PoolPoint operator /(PoolPoint a, double b) => new(a.X / b, a.Y / b);
}

internal sealed class PoolBall
{
    public int Id { get; set; }
    public PoolPoint Position { get; set; }
    public PoolPoint Velocity { get; set; }
    public bool Pocketed { get; set; }
    public double Roll { get; set; }
    internal PoolBall Copy() => new() { Id = Id, Position = Position, Velocity = Velocity, Pocketed = Pocketed, Roll = Roll };
}
internal sealed class PoolShotLedger
{
    public int Shooter { get; set; }
    public int? FirstHit { get; set; }
    public List<int> Potted { get; set; } = [];
    public bool RailAfterContact { get; set; }
    public bool EightLegalAtStart { get; set; }
    public int Ticks { get; set; }
}
internal sealed class PoolState
{
    public PoolBall[] Balls { get; set; } = [];
    public bool Practice { get; set; }
    public bool Moving { get; set; }
    public bool BallInHand { get; set; }
    public bool Break { get; set; } = true;
    public int Player { get; set; }
    public int? SolidsPlayer { get; set; }
    public int? Winner { get; set; }
    public int ShotNumber { get; set; }
    public string Message { get; set; } = "Aim at the rack to break.";
    public PoolShotLedger Shot { get; set; } = new();
}
internal readonly record struct PoolLine(PoolPoint From, PoolPoint To, int Kind);
internal sealed record PoolGuide(PoolLine[] Lines, PoolPoint? Ghost, int? FirstBall, bool Legal);
internal readonly record struct PoolShot(double Angle, double Power);
internal enum PoolDifficulty { Easy, Normal, Hard }

internal sealed class PoolGame
{
    internal const double Width = 800, Height = 400, Radius = 9, PocketRadius = 19, MaxSpeed = 1050, Friction = 110;
    internal const double FixedStep = 1d / 240;
    internal static readonly PoolPoint[] Pockets = [new(0, 0), new(400, 0), new(800, 0), new(0, 400), new(400, 400), new(800, 400)];
    internal PoolState State { get; private set; }
    internal event Action<PoolBall>? Pocketed;
    internal PoolBall Cue => State.Balls[0];
    internal PoolGame(bool practice = false, int? seed = null) { State = Rack(practice, seed); }
    internal PoolGame(PoolState saved)
    {
        if (!Valid(saved)) throw new ArgumentException("Pool state is invalid.");
        State = Clone(saved); State.Balls = State.Balls.OrderBy(ball => ball.Id).ToArray();
    }
    internal static PoolState Rack(bool practice, int? seed = null)
    {
        var random = seed is { } value ? new Random(value) : new Random();
        var remaining = Enumerable.Range(1, 15).Where(id => id != 8).OrderBy(_ => random.Next()).ToList();
        var rack = new int[15]; rack[4] = 8;
        rack[10] = remaining.First(id => id < 8); remaining.Remove(rack[10]);
        rack[14] = remaining.First(id => id > 8); remaining.Remove(rack[14]);
        for (var index = 0; index < rack.Length; index++) if (rack[index] == 0) { rack[index] = remaining[0]; remaining.RemoveAt(0); }
        var balls = new PoolBall[16]; balls[0] = new() { Id = 0, Position = new(200, 200) };
        var next = 0;
        for (var row = 0; row < 5; row++) for (var column = 0; column <= row; column++)
        {
            var id = rack[next++]; balls[id] = new() { Id = id, Position = new(585 + row * 18.2 * Math.Sqrt(3) / 2, 200 + (column - row / 2d) * 18.2) };
        }
        return new() { Balls = balls, Practice = practice };
    }
    internal PoolState Snapshot() => Clone(State);
    private static PoolState Clone(PoolState value) => new()
    {
        Balls = value.Balls.Select(ball => ball.Copy()).ToArray(), Practice = value.Practice, Moving = value.Moving, BallInHand = value.BallInHand,
        Break = value.Break, Player = value.Player, SolidsPlayer = value.SolidsPlayer, Winner = value.Winner, ShotNumber = value.ShotNumber,
        Message = value.Message, Shot = new() { Shooter = value.Shot.Shooter, FirstHit = value.Shot.FirstHit, Potted = [.. value.Shot.Potted],
            RailAfterContact = value.Shot.RailAfterContact, EightLegalAtStart = value.Shot.EightLegalAtStart, Ticks = value.Shot.Ticks }
    };
    internal static bool Valid(PoolState? value) => value is { Balls.Length: 16, Shot: not null, Message.Length: <= 400 } &&
        value.Player is 0 or 1 && value.SolidsPlayer is null or 0 or 1 && value.Winner is null or 0 or 1 && value.ShotNumber is >= 0 and <= 1_000_000 &&
        value.Balls.All(ball => ball != null && ball.Id is >= 0 and <= 15 && Finite(ball.Position) && Finite(ball.Velocity) &&
            ball.Position.X is >= -40 and <= Width + 40 && ball.Position.Y is >= -40 and <= Height + 40 && ball.Velocity.Length <= MaxSpeed * 1.5 && double.IsFinite(ball.Roll)) &&
        value.Balls.Select(ball => ball.Id).Distinct().Count() == 16 && value.Shot.Potted is { Count: <= 16 } &&
        value.Shot.Potted.All(id => id is >= 0 and <= 15) && value.Shot.Shooter is 0 or 1 && value.Shot.Ticks is >= 0 and <= 7200 && value.Shot.FirstHit is null or >= 1 and <= 15;
    private static bool Finite(PoolPoint point) => double.IsFinite(point.X) && double.IsFinite(point.Y);

    internal int Remaining(int player) => State.SolidsPlayer == null ? State.Balls.Count(ball => ball.Id is > 0 and not 8 && !ball.Pocketed)
        : State.Balls.Count(ball => !ball.Pocketed && Own(ball.Id, player));
    internal bool Own(int id, int player) => id != 0 && id != 8 && State.SolidsPlayer is { } solids && (id < 8) == (solids == player);
    internal bool LegalTarget(int id) => id > 0 && (State.Practice || State.SolidsPlayer == null ? State.Practice || id != 8 : Remaining(State.Player) == 0 ? id == 8 : Own(id, State.Player));

    internal bool Shoot(double angle, double power)
    {
        if (State.Moving || State.BallInHand || State.Winner != null || !double.IsFinite(angle) || !double.IsFinite(power) || power is < .05 or > 1) return false;
        State.Shot = new() { Shooter = State.Player, EightLegalAtStart = LegalTarget(8) }; State.ShotNumber++;
        foreach (var ball in State.Balls) ball.Velocity = default;
        Cue.Velocity = new PoolPoint(Math.Cos(angle), Math.Sin(angle)) * (MaxSpeed * power); Cue.Pocketed = false;
        State.Moving = true; State.Message = "Balls in motion."; return true;
    }
    internal bool PlaceCue(PoolPoint point)
    {
        if (!State.BallInHand || State.Moving || !CanPlace(point)) return false;
        Cue.Position = point; Cue.Velocity = default; Cue.Pocketed = false; State.BallInHand = false; State.Message = "Cue ball placed. Aim your shot."; return true;
    }
    internal bool CanPlace(PoolPoint point) => Finite(point) && point.X >= Radius + 2 && point.X <= Width - Radius - 2 &&
        point.Y >= Radius + 2 && point.Y <= Height - Radius - 2 && Pockets.All(pocket => (pocket - point).Length > PocketRadius + Radius) &&
        State.Balls.All(ball => ball.Id == 0 || ball.Pocketed || (ball.Position - point).Length >= Radius * 2 + .2);

    internal bool Step()
    {
        if (!State.Moving) return false;
        var shot = State.Shot; shot.Ticks++;
        foreach (var ball in State.Balls)
        {
            if (ball.Pocketed) continue;
            var speed = ball.Velocity.Length;
            if (speed < 1.2) { ball.Velocity = default; continue; }
            var movement = ball.Velocity * FixedStep; ball.Position += movement; ball.Roll += movement.Length / Radius;
            ball.Velocity *= Math.Max(0, speed - Friction * FixedStep) / speed;
            if (Pockets.Any(pocket => (ball.Position - pocket).Length < PocketRadius))
            { ball.Pocketed = true; ball.Velocity = default; shot.Potted.Add(ball.Id); Pocketed?.Invoke(ball.Copy()); continue; }
            var position = ball.Position; var velocity = ball.Velocity; var rail = false;
            if (position.X < Radius) { position = position with { X = Radius }; velocity = velocity with { X = Math.Abs(velocity.X) * .88 }; rail = true; }
            if (position.X > Width - Radius) { position = position with { X = Width - Radius }; velocity = velocity with { X = -Math.Abs(velocity.X) * .88 }; rail = true; }
            if (position.Y < Radius) { position = position with { Y = Radius }; velocity = velocity with { Y = Math.Abs(velocity.Y) * .88 }; rail = true; }
            if (position.Y > Height - Radius) { position = position with { Y = Height - Radius }; velocity = velocity with { Y = -Math.Abs(velocity.Y) * .88 }; rail = true; }
            ball.Position = position; ball.Velocity = velocity;
            if (rail && shot.FirstHit != null) shot.RailAfterContact = true;
        }
        for (var i = 0; i < State.Balls.Length; i++) for (var j = i + 1; j < State.Balls.Length; j++)
        {
            var a = State.Balls[i]; var b = State.Balls[j]; if (a.Pocketed || b.Pocketed) continue;
            var between = b.Position - a.Position; var distance = between.Length;
            if (distance >= Radius * 2) continue;
            var normal = distance > .00001 ? between / distance : new PoolPoint(1, 0);
            var correction = normal * ((Radius * 2 - distance + .001) / 2); a.Position -= correction; b.Position += correction;
            var approach = (a.Velocity - b.Velocity).Dot(normal);
            if (approach <= 0) continue;
            var impulse = normal * (approach * .985); a.Velocity -= impulse; b.Velocity += impulse;
            if (shot.FirstHit == null && (a.Id == 0 || b.Id == 0)) shot.FirstHit = a.Id == 0 ? b.Id : a.Id;
        }
        if (shot.Ticks >= 7200 || State.Balls.All(ball => ball.Pocketed || ball.Velocity.LengthSquared < 1.44)) FinishShot();
        return State.Moving;
    }
    internal void Settle() { for (var count = 0; State.Moving && count < 7201; count++) Step(); }
    private void FinishShot()
    {
        State.Moving = false; foreach (var ball in State.Balls) ball.Velocity = default;
        var shot = State.Shot; var scratch = shot.Potted.Contains(0); State.Break = false;
        if (State.Practice)
        {
            State.BallInHand = scratch; if (scratch) RespotCue();
            if (State.Balls.Where(ball => ball.Id != 0).All(ball => ball.Pocketed)) { State.Winner = 0; State.Message = "Rack cleared."; }
            else State.Message = scratch ? "Scratch. Click the table to place the cue ball." : shot.Potted.Count > 0 ? $"{shot.Potted.Count} potted. Keep going." : "Line up the next shot.";
            return;
        }
        if (shot.Potted.Contains(8))
        {
            State.Winner = shot.EightLegalAtStart && shot.FirstHit == 8 && !scratch ? shot.Shooter : 1 - shot.Shooter;
            State.Message = $"Player {State.Winner + 1} wins." + (State.Winner != shot.Shooter ? " The 8 was potted early or with a foul." : ""); return;
        }
        var wrongFirst = shot.FirstHit is { } first && (State.SolidsPlayer == null ? first == 8 : shot.EightLegalAtStart ? first != 8 : !Own(first, shot.Shooter));
        var noRail = shot.FirstHit != null && !shot.RailAfterContact && shot.Potted.Count == 0;
        var foul = scratch || shot.FirstHit == null || wrongFirst || noRail;
        if (!foul && State.SolidsPlayer == null && shot.Potted.FirstOrDefault(id => id is > 0 and not 8) is var assigned && assigned != 0)
            State.SolidsPlayer = assigned < 8 ? shot.Shooter : 1 - shot.Shooter;
        var continues = !foul && shot.Potted.Any(id => Own(id, shot.Shooter));
        State.Player = continues ? shot.Shooter : 1 - shot.Shooter; State.BallInHand = foul;
        if (foul) RespotCue();
        State.Message = foul ? (scratch ? "Scratch. " : shot.FirstHit == null ? "No object ball hit. " : wrongFirst ? "Wrong ball first. " : "No pocket or rail after contact. ") + $"Player {State.Player + 1} has ball in hand."
            : continues ? $"Player {State.Player + 1} continues." : $"Player {State.Player + 1}'s turn.";
    }
    private void RespotCue()
    {
        Cue.Pocketed = false; Cue.Velocity = default;
        for (var x = 180d; x < Width - 30; x += 40) for (var y = 40d; y < Height - 30; y += 40)
            if (CanPlace(new(x, y))) { Cue.Position = new(x, y); return; }
    }

    internal PoolGuide Project(double angle, double power)
    {
        if (!double.IsFinite(angle) || !double.IsFinite(power) || State.Moving || Cue.Pocketed) return new([], null, null, true);
        var direction = new PoolPoint(Math.Cos(angle), Math.Sin(angle));
        var distance = Math.Pow(MaxSpeed * Math.Clamp(power, .05, 1), 2) / (2 * Friction);
        var lines = new List<PoolLine>(); var hit = Trace(Cue.Position, direction, distance, 0, 0, lines, 2);
        if (hit.Ball == null) return new(lines.ToArray(), null, null, true);
        var target = State.Balls[hit.Ball.Value]; var normal = (target.Position - hit.Position).Unit;
        direction = hit.Direction;
        var dot = Math.Max(0, direction.Dot(normal)); var remaining = hit.Remaining;
        Trace(target.Position, normal, remaining * dot * dot, target.Id, 1, lines, 1);
        var tangent = direction - normal * dot;
        if (tangent.Length > .03) Trace(hit.Position, tangent.Unit, remaining * tangent.LengthSquared, 0, 2, lines, 1, target.Id);
        return new(lines.ToArray(), hit.Position, target.Id, LegalTarget(target.Id));
    }
    private (int? Ball, PoolPoint Position, double Distance, PoolPoint Direction, double Remaining) Trace(PoolPoint start, PoolPoint direction, double distance, int ignore, int kind, List<PoolLine> lines, int bounces, int alsoIgnore = -1)
    {
        var travelled = 0d;
        for (var bounce = 0; bounce <= bounces && distance > .1; bounce++)
        {
            var horizontal = direction.X > .000001 ? (Width - Radius - start.X) / direction.X : direction.X < -.000001 ? (Radius - start.X) / direction.X : double.PositiveInfinity;
            var vertical = direction.Y > .000001 ? (Height - Radius - start.Y) / direction.Y : direction.Y < -.000001 ? (Radius - start.Y) / direction.Y : double.PositiveInfinity;
            var wall = Math.Max(0, Math.Min(horizontal, vertical)); var nearest = Math.Min(distance, wall); int? hit = null; var pocketed = false;
            foreach (var ball in State.Balls.Where(ball => !ball.Pocketed && ball.Id != ignore && ball.Id != alsoIgnore))
            {
                var at = RayCircle(start, direction, ball.Position, Radius * 2);
                if (at > .01 && at < nearest) { nearest = at; hit = ball.Id; }
            }
            foreach (var pocket in Pockets)
            {
                var at = RayCircle(start, direction, pocket, PocketRadius);
                if (at > .01 && at < nearest) { nearest = at; hit = null; pocketed = true; }
            }
            var end = start + direction * nearest; lines.Add(new(start, end, kind)); travelled += nearest;
            if (hit != null || pocketed || nearest >= distance - .01) return (hit, end, travelled, direction, Math.Max(0, distance - nearest));
            distance = Math.Max(0, distance - nearest) * .77;
            direction = Math.Abs(horizontal - vertical) < .01 ? direction * -1 : horizontal < vertical ? direction with { X = -direction.X } : direction with { Y = -direction.Y };
            start = end + direction * .02;
        }
        return (null, start, travelled, direction, 0);
    }
    private static double RayCircle(PoolPoint origin, PoolPoint direction, PoolPoint center, double radius)
    {
        var offset = origin - center; var projection = offset.Dot(direction); var discriminant = projection * projection - offset.LengthSquared + radius * radius;
        return discriminant >= 0 ? -projection - Math.Sqrt(discriminant) : double.PositiveInfinity;
    }

    internal PoolShot ComputerShot(PoolDifficulty difficulty, Random? random = null)
    {
        random ??= Random.Shared;
        if (State.BallInHand)
        {
            RespotCue(); PlaceCue(Cue.Position);
        }
        if (State.Break) return new(Math.Atan2(200 - Cue.Position.Y, 585 - Cue.Position.X), .95);
        (double Cost, double Angle, double Power)? best = null;
        foreach (var ball in State.Balls.Where(ball => !ball.Pocketed && LegalTarget(ball.Id))) foreach (var pocket in Pockets)
        {
            var toward = (pocket - ball.Position).Unit; var ghost = ball.Position - toward * (Radius * 2 + .1);
            if (ghost.X < Radius || ghost.X > Width - Radius || ghost.Y < Radius || ghost.Y > Height - Radius) continue;
            var aim = ghost - Cue.Position; var cut = aim.Unit.Dot(toward); if (cut < .18) continue;
            if (!Clear(Cue.Position, ghost, 0, ball.Id) || !Clear(ball.Position, pocket, ball.Id, 0)) continue;
            var objectDistance = (pocket - ball.Position).Length; var cost = objectDistance + aim.Length * .35 + (1 - cut) * 500;
            var power = Math.Clamp(Math.Sqrt(2 * Friction * (aim.Length + objectDistance / (cut * cut))) / MaxSpeed * 1.08, .14, .95);
            if (best == null || cost < best.Value.Cost) best = (cost, Math.Atan2(aim.Y, aim.X), power);
        }
        var target = State.Balls.Where(ball => !ball.Pocketed && LegalTarget(ball.Id)).OrderBy(ball => (ball.Position - Cue.Position).LengthSquared).FirstOrDefault();
        var angle = best?.Angle ?? (target == null ? 0 : Math.Atan2(target.Position.Y - Cue.Position.Y, target.Position.X - Cue.Position.X));
        var error = difficulty switch { PoolDifficulty.Easy => 3.2, PoolDifficulty.Hard => .2, _ => 1.0 };
        return new(angle + (random.NextDouble() - .5) * 2 * error * Math.PI / 180, best?.Power ?? .55);
    }
    private bool Clear(PoolPoint from, PoolPoint to, int ignore, int other)
    {
        var ray = to - from; var length = ray.Length; var direction = ray.Unit;
        return State.Balls.Where(ball => !ball.Pocketed && ball.Id != ignore && ball.Id != other)
            .All(ball => { var distance = RayCircle(from, direction, ball.Position, Radius * 2 + .2); return distance <= .01 || distance >= length - .1; });
    }
}
