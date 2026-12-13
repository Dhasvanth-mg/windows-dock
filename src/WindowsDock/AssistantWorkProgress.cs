namespace WindowsDock;

internal sealed class AssistantWorkProgress(TimeProvider? clock = null)
{
    private readonly TimeProvider clock = clock ?? TimeProvider.System;
    private long started;
    private TimeSpan stopped;
    internal bool Active { get; private set; }
    internal string Stage { get; private set; } = "Working";
    internal TimeSpan Elapsed => Active ? clock.GetElapsedTime(started) : stopped;
    internal string Display => Stage.TrimEnd('…', '.') + " · " + (Elapsed.TotalHours >= 1 ? Elapsed.ToString(@"h\:mm\:ss") : Elapsed.ToString(@"m\:ss"));
    internal void Start(string stage = "Starting") { started = clock.GetTimestamp(); stopped = default; Stage = stage; Active = true; }
    internal void Update(string stage) { if (Active) Stage = stage; }
    internal void Finish() { stopped = Elapsed; Active = false; }
}
