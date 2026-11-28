using Xunit;

namespace WindowsDock.Tests;

public sealed class PoolGameTests
{
    [Fact]
    public void RackContainsAllBallsAndNoOverlappingCenters()
    {
        var game = new PoolGame(seed: 7);
        Assert.Equal(Enumerable.Range(0, 16), game.State.Balls.Select(ball => ball.Id));
        Assert.Equal(585 + 2 * 18.2 * Math.Sqrt(3) / 2, game.State.Balls[8].Position.X, 5);
        Assert.Equal(200, game.State.Balls[8].Position.Y);
        foreach (var a in game.State.Balls) foreach (var b in game.State.Balls)
            if (a.Id != b.Id) Assert.True((a.Position - b.Position).Length >= PoolGame.Radius * 2);
    }

    [Fact]
    public void BreakTransfersMomentumSettlesAndRejectsDuplicateOrInvalidShots()
    {
        var game = new PoolGame(true, 5);
        Assert.False(game.Shoot(double.NaN, .5)); Assert.False(game.Shoot(0, 1.1));
        Assert.True(game.Shoot(0, .95)); Assert.False(game.Shoot(.5, .8));
        game.Settle(); Assert.False(game.State.Moving); Assert.NotNull(game.State.Shot.FirstHit);
        Assert.All(game.State.Balls, ball => Assert.Equal(default, ball.Velocity));
        Assert.True(PoolGame.Valid(game.Snapshot()));
    }

    [Fact]
    public void ScratchesGiveBallInHandAndCuePlacementMustAvoidBallsAndPockets()
    {
        var game = Isolated(false, 1, 8); game.Cue.Position = new(400, 80);
        Assert.True(game.Shoot(-Math.PI / 2, .4)); game.Settle();
        Assert.True(game.State.BallInHand); Assert.Equal(1, game.State.Player); Assert.False(game.Cue.Pocketed);
        Assert.False(game.PlaceCue(new(0, 0))); Assert.False(game.PlaceCue(game.State.Balls[1].Position));
        Assert.True(game.PlaceCue(new(240, 160))); Assert.False(game.State.BallInHand);
    }

    [Fact]
    public void PottingTheLastSolidKeepsTheTurnAndMakesTheEightLegal()
    {
        var game = Isolated(false, 1, 8); game.State.SolidsPlayer = 0;
        game.Cue.Position = new(400, 120); game.State.Balls[1].Position = new(400, 50);
        Assert.True(game.Shoot(-Math.PI / 2, .45)); game.Settle();
        Assert.True(game.State.Balls[1].Pocketed); Assert.False(game.State.BallInHand);
        Assert.Equal(0, game.State.Player); Assert.True(game.LegalTarget(8));
    }

    [Fact]
    public void LegalEightWinsAndEarlyEightLoses()
    {
        var winning = Isolated(false, 8); winning.State.SolidsPlayer = 0;
        winning.Cue.Position = new(400, 120); winning.State.Balls[8].Position = new(400, 50);
        Assert.True(winning.Shoot(-Math.PI / 2, .45)); winning.Settle(); Assert.Equal(0, winning.State.Winner);
        var early = Isolated(false, 1, 8); early.State.SolidsPlayer = 0;
        early.Cue.Position = new(400, 120); early.State.Balls[8].Position = new(400, 50); early.State.Balls[1].Position = new(650, 250);
        Assert.True(early.Shoot(-Math.PI / 2, .45)); early.Settle(); Assert.Equal(1, early.State.Winner);
    }

    [Fact]
    public void ProjectionLocatesFirstContactAndDoesNotMutateTheGame()
    {
        var game = Isolated(true, 3, 8); game.Cue.Position = new(200, 200); game.State.Balls[3].Position = new(400, 200);
        var snapshot = game.Snapshot(); var guide = game.Project(0, .6);
        Assert.Equal(3, guide.FirstBall); Assert.NotNull(guide.Ghost);
        Assert.Equal(382, guide.Ghost!.Value.X, 3); Assert.True(guide.Lines.Length >= 2);
        Assert.Equal(snapshot.Balls[0].Position, game.Cue.Position); Assert.False(game.State.Moving);
        Assert.True(game.Project(0, .9).Lines.Sum(line => (line.To - line.From).Length) >= game.Project(0, .1).Lines.Sum(line => (line.To - line.From).Length));
    }

    [Fact]
    public void ComputerFindsAPlayableShotAndCanPlaceAfterAFoul()
    {
        var game = Isolated(false, 1, 8); game.State.Break = false; game.State.SolidsPlayer = 0; game.State.Player = 0;
        game.Cue.Position = new(400, 130); game.State.Balls[1].Position = new(400, 50); game.State.BallInHand = true;
        var shot = game.ComputerShot(PoolDifficulty.Hard, new Random(12));
        Assert.False(game.State.BallInHand); Assert.InRange(shot.Power, .05, 1); Assert.True(double.IsFinite(shot.Angle));
        Assert.True(game.Shoot(shot.Angle, shot.Power)); game.Settle(); Assert.False(game.State.Moving);
    }

    [Fact]
    public void HardComputerPotsAnUnobstructedBallFromItsOwnGroup()
    {
        var game = Isolated(false, 1, 8); game.State.SolidsPlayer = 0;
        game.Cue.Position = new(400, 130); game.State.Balls[1].Position = new(400, 50);
        var shot = game.ComputerShot(PoolDifficulty.Hard, new Random(15));
        Assert.True(game.Shoot(shot.Angle, shot.Power)); game.Settle();
        Assert.True(game.State.Balls[1].Pocketed); Assert.False(game.State.BallInHand);
        Assert.Equal(0, game.State.Player);
    }

    [Fact]
    public void SavedStatesAreIndependentAndUntrustedCoordinatesAreRejected()
    {
        var game = new PoolGame(); var copy = game.Snapshot(); copy.Balls[0].Position = new(15, 30);
        Assert.NotEqual(copy.Balls[0].Position, game.Cue.Position);
        var resumed = new PoolGame(copy); Assert.Equal(new PoolPoint(15, 30), resumed.Cue.Position);
        copy.Balls[0].Position = new(double.NaN, 0); Assert.False(PoolGame.Valid(copy)); Assert.Throws<ArgumentException>(() => new PoolGame(copy));
    }

    private static PoolGame Isolated(bool practice, params int[] present)
    {
        var game = new PoolGame(practice, 4); game.State.Break = false;
        foreach (var ball in game.State.Balls) if (ball.Id != 0) ball.Pocketed = !present.Contains(ball.Id);
        if (present.Contains(8)) game.State.Balls[8].Position = new(650, 300);
        return game;
    }
}
