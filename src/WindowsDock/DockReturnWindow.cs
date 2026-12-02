namespace WindowsDock;

internal sealed class DockReturnWindow
{
    internal const long DurationMilliseconds = 40_000;
    internal bool Pending { get; private set; }
    internal long HiddenAt { get; private set; }
    internal void Hide(long now) { HiddenAt = now; Pending = true; }
    internal void Clear() => Pending = false;
    internal bool IsRecent(long now) => Pending && now >= HiddenAt && now - HiddenAt < DurationMilliseconds;
    internal long Remaining(long now) => IsRecent(now) ? DurationMilliseconds - (now - HiddenAt) : 0;
    internal static bool IsRecent(DateTimeOffset saved, DateTimeOffset now) => now >= saved && now - saved < TimeSpan.FromMilliseconds(DurationMilliseconds);
}
