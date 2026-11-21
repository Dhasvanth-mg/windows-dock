using System.ComponentModel;
using System.Diagnostics;

namespace WindowsDock;

internal enum DockJobStatus { Running, Completed, Failed, Canceled, Interrupted }
internal sealed record JobCheckpoint(string Stage, string Detail, DateTimeOffset At);
internal sealed record JobCanvas(Guid? Space, Guid Board, Guid[] Items);

internal sealed record DockJob(Guid Id, string Role, string Task, string? Workspace, DateTimeOffset Started,
    DockJobStatus Status, int Worker, string Result, string? Proposal = null,
    JobCheckpoint[]? Checkpoints = null, string? Session = null, JobProvider? Provider = null, JobCanvas? Canvas = null)
{
    internal string Specialist => new DockHandoff(Role, Task).Name;
}

internal static class DockJobs
{
    internal const string DataFile = "assistant-jobs.json";

    internal static DockJob[] Load() => (DockData.Read<DockJob[]>(DataFile) ?? [])
        .Select(job => job.Status == DockJobStatus.Running && !WorkerIsAlive(job)
            ? job with { Status = DockJobStatus.Interrupted }
            : job)
        .OrderByDescending(job => job.Started).ToArray();

    internal static void Save(DockJob job) => DockData.Update<DockJob[]>(DataFile, saved =>
    {
        var others = (saved ?? []).Where(item => item.Id != job.Id);
        return others.Append(job).OrderByDescending(item => item.Status == DockJobStatus.Running)
            .ThenByDescending(item => item.Started).Take(24).ToArray();
    });

    internal static DockJob Claim(DockJob job) => DockData.Update<DockJob[]>(DataFile, saved =>
    {
        var all = saved ?? [];
        if (all.Any(item => item.Id == job.Id && item.Status == DockJobStatus.Running && WorkerIsAlive(item)))
            throw new InvalidOperationException("This job is already running.");
        return [.. all.Where(item => item.Id != job.Id), job];
    }).First(item => item.Id == job.Id);

    internal static DockJob Checkpoint(DockJob job, string stage, string detail, string? session = null)
    {
        var next = job with
        {
            Checkpoints = [.. (job.Checkpoints ?? []).TakeLast(39), new(stage, DockDeskspaces.Clip(detail, 4000), DateTimeOffset.UtcNow)],
            Session = session ?? job.Session,
            Result = stage is "Provider response" or "Agent response" ? DockDeskspaces.Clip(detail, 48000) : job.Result
        };
        Save(next);
        return next;
    }

    private static bool WorkerIsAlive(DockJob job)
    {
        try
        {
            using var worker = Process.GetProcessById(job.Worker);
            return !worker.HasExited && worker.StartTime.ToUniversalTime() <= job.Started.UtcDateTime;
        }
        catch (Exception error) when (error is InvalidOperationException or Win32Exception or ArgumentException) { return false; }
    }
}
