using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace WindowsDock;

internal sealed class DockAgentUpdates
{
    private readonly ConcurrentQueue<string> pending = new();
    private readonly object gate = new();
    private TaskCompletionSource? editing;
    internal bool HasPending => !pending.IsEmpty;
    internal bool IsEditing { get { lock (gate) return editing != null; } }
    internal void Editing(bool value)
    {
        lock (gate)
        {
            if (value) editing ??= new(TaskCreationOptions.RunContinuationsAsynchronously);
            else { editing?.TrySetResult(); editing = null; }
        }
    }
    internal Task WaitForInputAsync(CancellationToken token)
    { lock (gate) return editing?.Task.WaitAsync(token) ?? Task.CompletedTask; }
    internal void Add(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 8000) throw new ArgumentException("Keep the update between 1 and 8000 characters.");
        pending.Enqueue(text.Trim());
        Editing(false);
    }
    internal string[] Drain()
    {
        var result = new List<string>();
        while (pending.TryDequeue(out var update)) result.Add(update);
        return result.ToArray();
    }
}
