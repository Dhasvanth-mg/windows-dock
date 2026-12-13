using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Channels;
using Xunit;

namespace WindowsDock.Tests;

public sealed class ModelResponseTests
{
    [Fact]
    public async Task SlowHeadersAndLongThinkingDoNotHitTheOldShortDeadlines()
    {
        var clock = new ManualClock(); using var server = new ResponseServer();
        using var client = ModelResponseDeadline.CreateClient(server);
        Assert.Equal(Timeout.InfiniteTimeSpan, client.Timeout);
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://fixture.invalid/responses");
        var stages = new List<string>();
        var reply = ChatGptPlan.SendResponseAsync(client, request, default, progress: stages.Add, clock: clock);
        await server.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        clock.Advance(TimeSpan.FromSeconds(100)); Assert.False(reply.IsCompleted);
        server.Headers.SetResult(); await server.Body.WaitForReads(1);
        clock.Advance(TimeSpan.FromMinutes(9)); Assert.False(reply.IsCompleted);
        server.Body.Push("data:{\"type\":\"response.in_progress\"}\n\n");
        await server.Body.WaitForReads(2);
        clock.Advance(TimeSpan.FromMinutes(9)); Assert.False(reply.IsCompleted);
        server.Body.Push("data: {\"type\":\"response.output_text.delta\",\"delta\":\"Map ready\"}\n\ndata: {\"type\":\"response.completed\"}\n\n");
        Assert.Equal("Map ready", await reply.WaitAsync(TimeSpan.FromSeconds(3)));
        Assert.Contains(stages, stage => stage.Contains("thinking"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HeaderAndSilentBodyTimeoutsExplainWhichPhaseStopped(bool body)
    {
        var clock = new ManualClock(); using var server = new ResponseServer();
        using var client = ModelResponseDeadline.CreateClient(server);
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://fixture.invalid/responses");
        var reply = ChatGptPlan.SendResponseAsync(client, request, default, clock: clock);
        await server.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        if (body) { server.Headers.SetResult(); await server.Body.WaitForReads(1); }
        clock.Advance(body ? TimeSpan.FromMinutes(11) : TimeSpan.FromMinutes(3));
        var error = await Assert.ThrowsAsync<ModelResponseTimeoutException>(() => reply);
        Assert.Contains(body ? "response data" : "headers", error.Message);
    }

    [Fact]
    public async Task HeartbeatsExtendIdleTimeButNotTheOverallBudget()
    {
        var clock = new ManualClock(); using var server = new ResponseServer();
        using var client = ModelResponseDeadline.CreateClient(server);
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://fixture.invalid/responses");
        var reply = ChatGptPlan.SendResponseAsync(client, request, default, clock: clock);
        server.Headers.SetResult(); await server.Body.WaitForReads(1);
        clock.Advance(TimeSpan.FromMinutes(9)); server.Body.Push(": keepalive\n\n"); await server.Body.WaitForReads(2);
        clock.Advance(TimeSpan.FromMinutes(9)); server.Body.Push(": keepalive\n\n"); await server.Body.WaitForReads(3);
        clock.Advance(TimeSpan.FromMinutes(3));
        var error = await Assert.ThrowsAsync<ModelResponseTimeoutException>(() => reply);
        Assert.Contains("20 minutes", error.Message); Assert.Contains("before the reply finished", error.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UserStopCancelsImmediatelyWithoutBecomingATimeout(bool body)
    {
        using var cancel = new CancellationTokenSource(); using var server = new ResponseServer();
        using var client = ModelResponseDeadline.CreateClient(server);
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://fixture.invalid/responses");
        var reply = ChatGptPlan.SendResponseAsync(client, request, cancel.Token);
        await server.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        if (body) { server.Headers.SetResult(); await server.Body.WaitForReads(1); }
        cancel.Cancel(); await Assert.ThrowsAnyAsync<OperationCanceledException>(() => reply);
    }

    [Fact]
    public async Task CompletedPayloadCanSupplyTextAndReasoningContentStaysPrivate()
    {
        using var server = new ResponseServer(); using var client = ModelResponseDeadline.CreateClient(server);
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://fixture.invalid/responses");
        var previews = new List<string>(); var stages = new List<string>();
        var reply = ChatGptPlan.SendResponseAsync(client, request, default, previews.Add, stages.Add);
        server.Headers.SetResult(); await server.Body.WaitForReads(1);
        server.Body.Push("data: {\"type\":\"response.reasoning_summary_text.delta\",\"delta\":\"Private test reasoning\"}\n\ndata: {\"type\":\"response.completed\",\"response\":{\"output\":[{\"content\":[{\"type\":\"output_text\",\"text\":\"Canvas changes ready\"}]}]}}\n\n");
        Assert.Equal("Canvas changes ready", await reply.WaitAsync(TimeSpan.FromSeconds(3)));
        Assert.DoesNotContain(previews.Concat(stages), text => text.Contains("Private test reasoning"));
    }

    [Fact]
    public async Task AnInterruptedStreamIsNotMistakenForASuccessfulReply()
    {
        using var server = new ResponseServer(); using var client = ModelResponseDeadline.CreateClient(server);
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://fixture.invalid/responses");
        var reply = ChatGptPlan.SendResponseAsync(client, request, default);
        server.Headers.SetResult(); await server.Body.WaitForReads(1);
        server.Body.Push("data: {\"type\":\"response.output_text.delta\",\"delta\":\"Partial map\"}\n\n"); server.Body.End();
        await Assert.ThrowsAsync<PlanException>(() => reply);
    }

    [Fact]
    public void WorkStatusShowsElapsedTimeAndStopsWhenTheRequestFinishes()
    {
        var clock = new ManualClock(); var progress = new AssistantWorkProgress(clock);
        progress.Start("Sending PDF…"); clock.Advance(TimeSpan.FromSeconds(95)); progress.Update("ChatGPT is thinking…");
        Assert.Equal("ChatGPT is thinking · 1:35", progress.Display);
        progress.Finish(); clock.Advance(TimeSpan.FromMinutes(2)); Assert.Equal(TimeSpan.FromSeconds(95), progress.Elapsed);
        progress.Start("Preparing changes"); Assert.Equal(TimeSpan.Zero, progress.Elapsed);
    }

    private sealed class ResponseServer : HttpMessageHandler
    {
        internal readonly TaskCompletionSource Entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly TaskCompletionSource Headers = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly ControlledStream Body = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Entered.TrySetResult(); await Headers.Task.WaitAsync(cancellationToken);
            return new(HttpStatusCode.OK) { Content = new StreamContent(Body) };
        }
    }
    private sealed class ControlledStream : Stream
    {
        private readonly Channel<byte[]> chunks = Channel.CreateUnbounded<byte[]>();
        private readonly Dictionary<int, TaskCompletionSource> waits = [];
        private byte[]? current; private int offset, reads;
        internal void Push(string text) => chunks.Writer.TryWrite(Encoding.UTF8.GetBytes(text));
        internal void End() => chunks.Writer.TryComplete();
        internal Task WaitForReads(int count)
        {
            lock (waits)
            {
                if (reads >= count) return Task.CompletedTask;
                if (!waits.TryGetValue(count, out var wait)) waits[count] = wait = new(TaskCreationOptions.RunContinuationsAsynchronously);
                return wait.Task.WaitAsync(TimeSpan.FromSeconds(3));
            }
        }
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            lock (waits) { reads++; foreach (var wait in waits.Where(pair => pair.Key <= reads)) wait.Value.TrySetResult(); }
            if (current == null || offset == current.Length)
            {
                if (!await chunks.Reader.WaitToReadAsync(cancellationToken)) return 0;
                current = await chunks.Reader.ReadAsync(cancellationToken); offset = 0;
            }
            var length = Math.Min(buffer.Length, current.Length - offset); current.AsMemory(offset, length).CopyTo(buffer); offset += length; return length;
        }
        public override bool CanRead => true; public override bool CanSeek => false; public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() => throw new NotSupportedException(); public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException(); public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
    private sealed class ManualClock : TimeProvider
    {
        private long now; private readonly List<ClockTimer> timers = [];
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => now;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddTicks(now);
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        { var timer = new ClockTimer(this, callback, state); timers.Add(timer); timer.Change(dueTime, period); return timer; }
        internal void Advance(TimeSpan time) { now += time.Ticks; foreach (var timer in timers.ToArray()) timer.Fire(); }
        private sealed class ClockTimer(ManualClock clock, TimerCallback callback, object? state) : ITimer
        {
            private long due; private bool disposed;
            public bool Change(TimeSpan dueTime, TimeSpan period) { due = dueTime == Timeout.InfiniteTimeSpan ? long.MaxValue : clock.now + dueTime.Ticks; return !disposed; }
            internal void Fire() { if (!disposed && due <= clock.now) { due = long.MaxValue; callback(state); } }
            public void Dispose() => disposed = true; public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
        }
    }
}
