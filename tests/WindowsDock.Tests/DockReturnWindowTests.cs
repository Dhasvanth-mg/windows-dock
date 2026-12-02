using System.Text.Json;
using Xunit;

namespace WindowsDock.Tests;

public sealed class DockReturnWindowTests
{
    [Fact]
    public void AReturnIsRecentBeforeFortySecondsAndExpiresAtTheBoundary()
    {
        var window = new DockReturnWindow(); Assert.False(window.IsRecent(0));
        window.Hide(1000); Assert.True(window.IsRecent(1000)); Assert.True(window.IsRecent(40999));
        Assert.Equal(1, window.Remaining(40999)); Assert.False(window.IsRecent(41000)); Assert.Equal(0, window.Remaining(41000));
    }
    [Fact]
    public void ANewHideStartsANewIntervalAndExplicitCloseClearsIt()
    {
        var window = new DockReturnWindow(); window.Hide(0); window.Hide(35000);
        Assert.True(window.IsRecent(74999)); Assert.False(window.IsRecent(75000));
        window.Clear(); Assert.False(window.Pending); Assert.False(window.IsRecent(36000));
        window.Hide(1000); Assert.False(window.IsRecent(999));
    }
    [Fact]
    public void PersistedReturnsRejectExpiredAndFutureTimestamps()
    {
        var saved = DateTimeOffset.Parse("2026-11-30T12:00:00Z");
        Assert.True(DockReturnWindow.IsRecent(saved, saved.AddMilliseconds(39999)));
        Assert.False(DockReturnWindow.IsRecent(saved, saved.AddSeconds(40)));
        Assert.False(DockReturnWindow.IsRecent(saved, saved.AddMilliseconds(-1)));
    }
    [Fact]
    public void CheckpointsRetainCompactCodingAndChatIdentityAndLegacyDataIsNotAQuickReturn()
    {
        var state = new DashboardViewState("Agents", 3, Guid.NewGuid(), 182, DateTimeOffset.UtcNow, true, true, AgentProvider.Claude, "selected-session");
        Assert.Equal(state, JsonSerializer.Deserialize<DashboardViewState>(JsonSerializer.Serialize(state)));
        var old = JsonSerializer.Deserialize<DashboardViewState>("{\"Page\":\"Play\",\"AssistantRole\":3,\"Chat\":null,\"Scroll\":0,\"Saved\":\"2026-11-30T12:00:00Z\"}");
        Assert.NotNull(old); Assert.False(old.Temporary); Assert.False(old.Compact);
    }
}
