using System.Text.Json;
using System.Windows;
using Xunit;

namespace WindowsDock.Tests;

[Collection("DockData")]
public sealed class ContinuousScreenTests
{
    private sealed class App : IDisposable
    {
        internal DateTimeOffset Now = DateTimeOffset.UtcNow;
        internal DesktopTarget Target = new(444, 555, "Compose message", "Fixture", new Rect(0, 0, 800, 600));
        internal string Value = "";
        internal readonly List<string> Applied = [];
        internal readonly DockDesktopSession Session;
        internal App(bool automatic = true)
        {
            Session = new(target => target == Target, (_, image, token) =>
                new(Guid.NewGuid(), Target, [new("field", "Subject", "Edit", new Rect(10, 10, 300, 30), false, true, false, Value)],
                    image ? new("fixture.png", "image/png", [1, 2, 3]) : null, 800, 600, Now),
                (_, action, args, token) => { token.ThrowIfCancellationRequested(); Value = args.GetProperty("text").GetString()!; Applied.Add(Value); return "Text updated"; }, () => Now);
            Session.Allow("coding", Target, automatic, true);
        }
        public void Dispose() => Session.Dispose();
    }
    private static string Read => "{\"dock\":\"read\",\"tool\":\"screen_read\"}";
    private static JsonElement Current(IReadOnlyList<(bool User, string Text)> messages)
    {
        var latest = messages.Last(message => message.User && message.Text.StartsWith('{') && message.Text.Contains("\"toolResult\""));
        using var envelope = JsonDocument.Parse(latest.Text);
        using var tool = JsonDocument.Parse(envelope.RootElement.GetProperty("toolResult").GetString()!);
        return tool.RootElement.TryGetProperty("currentWindow", out var window) ? JsonDocument.Parse(window.GetString()!).RootElement.Clone() : tool.RootElement.Clone();
    }
    private static string Edit(JsonElement current, string text) => JsonSerializer.Serialize(new { dock = "apply", actions = new[] {
        new { name = "screen_set_text", args = new { observation = current.GetProperty("observation").GetString(), element = "field", text } } } });

    [Fact]
    public async Task OneGrantCompletesManyStepsWithFreshStateAndBoundedContext()
    {
        using var app = new App(); var calls = 0; var imagePositions = new List<int>(); var clears = 0;
        var reply = await DockAssistantTurn.RunAsync("coding", "Help", [(true, "Finish this task")], (instructions, messages, _) =>
        {
            calls++; Assert.Contains("Do not ask permission for every step", instructions);
            Assert.Contains(messages, message => message.User && message.Text == "Finish this task");
            Assert.True(messages.Count < 10);
            if (calls == 1) return Task.FromResult(Read);
            var current = Current(messages); Assert.True(current.GetProperty("has_image").GetBoolean());
            Assert.Equal(app.Value, current.GetProperty("controls")[0].GetProperty("value").GetString());
            if (app.Applied.Count == 12) return Task.FromResult("Completed all twelve steps.");
            return Task.FromResult(Edit(current, "Step " + calls));
        }, _ => { }, default, desktop: app.Session, screenImage: (index, _) => imagePositions.Add(index), clearScreenImages: () => clears++);
        Assert.Equal(12, app.Applied.Count); Assert.Empty(reply.Actions); Assert.False(reply.Paused);
        Assert.Contains("Completed", reply.Text); Assert.Equal(13, imagePositions.Count); Assert.Equal(13, clears);
    }

    [Fact]
    public async Task AnUpdateArrivingDuringTheModelCallSupersedesItsOldAction()
    {
        using var app = new App(); var updates = new DockAgentUpdates(); var calls = 0;
        var reply = await DockAssistantTurn.RunAsync("coding", "Help", [(true, "Use the original subject")], (_, messages, _) =>
        {
            calls++;
            if (calls == 1) return Task.FromResult(Read);
            if (calls == 2) { updates.Add("Use the corrected subject instead"); return Task.FromResult(Edit(Current(messages), "Old subject")); }
            Assert.Contains(messages, message => message.User && message.Text.Contains("corrected subject"));
            return Task.FromResult(app.Applied.Count == 0 ? Edit(Current(messages), "Corrected subject") : "Done");
        }, _ => { }, default, desktop: app.Session, updates: updates);
        Assert.Equal("Corrected subject", Assert.Single(app.Applied)); Assert.Empty(reply.Actions);
    }

    [Fact]
    public async Task EditingLiveGuidanceHoldsInputUntilTheUpdateIsSubmitted()
    {
        using var app = new App(); var updates = new DockAgentUpdates(); var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var calls = 0;
        var run = DockAssistantTurn.RunAsync("coding", "Help", [(true, "Work")], (_, messages, _) =>
        {
            calls++;
            if (calls == 1) return Task.FromResult(Read);
            if (calls == 2) { updates.Editing(true); ready.SetResult(); return Task.FromResult(Edit(Current(messages), "Before update")); }
            return Task.FromResult(app.Applied.Count == 0 ? Edit(Current(messages), "After update") : "Done");
        }, _ => { }, default, desktop: app.Session, updates: updates);
        await ready.Task.WaitAsync(TimeSpan.FromSeconds(3)); Assert.Empty(app.Applied);
        updates.Add("Change the subject first"); await run;
        Assert.Equal("After update", Assert.Single(app.Applied));
    }

    [Fact]
    public async Task UntilStoppedAccessSurvivesTimeButStopCancelsTheModel()
    {
        using var app = new App(); app.Now = app.Now.AddHours(4);
        Assert.True(app.Session.AutomaticFor("coding")); Assert.False(app.Session.AutomaticFor("research"));
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var run = DockAssistantTurn.RunAsync("coding", "Help", [(true, "Work")], async (_, _, token) =>
        { ready.SetResult(); await Task.Delay(Timeout.InfiniteTimeSpan, token); return "Never"; }, _ => { }, default, desktop: app.Session);
        await ready.Task.WaitAsync(TimeSpan.FromSeconds(3)); app.Session.Stop();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run); Assert.Empty(app.Applied);
    }

    [Fact]
    public async Task ReviewModeDoesNotAutomaticallyApplyScreenActions()
    {
        using var app = new App(false); var calls = 0;
        var reply = await DockAssistantTurn.RunAsync("coding", "Help", [(true, "Work")], (_, messages, _) =>
            Task.FromResult(++calls == 1 ? Read : Edit(Current(messages), "Review first")), _ => { }, default, desktop: app.Session);
        Assert.Single(reply.Actions); Assert.Empty(app.Applied);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ScreenAccessNeverAutomaticallyApprovesOtherDockChanges(bool mixed)
    {
        using var app = new App(); var calls = 0;
        var reply = await DockAssistantTurn.RunAsync("coding", "Help", [(true, "Work")], (_, messages, _) =>
        {
            if (++calls == 1) return Task.FromResult(Read);
            var actions = new List<object> { new { name = "start_timer", args = new { minutes = 10 } } };
            if (mixed) actions.Add(new { name = "screen_set_text", args = new { observation = Current(messages).GetProperty("observation").GetString(), element = "field", text = "Not auto applied" } });
            return Task.FromResult(JsonSerializer.Serialize(new { dock = "apply", actions }));
        }, _ => { }, default, desktop: app.Session);
        Assert.Equal(mixed ? 2 : 1, reply.Actions.Length); Assert.Empty(app.Applied);
    }

    [Fact]
    public async Task RepeatedInvalidActionsPauseRatherThanLoopingOrActingBlindly()
    {
        using var app = new App(); var calls = 0;
        var reply = await DockAssistantTurn.RunAsync("coding", "Help", [(true, "Work")], (_, messages, _) => Task.FromResult(++calls == 1 ? Read :
            JsonSerializer.Serialize(new { dock = "apply", actions = new[] { new { name = "screen_set_text", args = new { observation = Guid.NewGuid(), element = "field", text = "Wrong" } } } })),
            _ => { }, default, desktop: app.Session);
        Assert.True(reply.Paused); Assert.Equal(4, calls); Assert.Empty(app.Applied);
    }

    [Fact]
    public async Task AStalledNativeRequestDoesNotCreateMoreWorkers()
    {
        using var release = new ManualResetEventSlim(); var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var calls = 0;
        var target = new DesktopTarget(1, 2, "Fixture", "Fixture", new Rect(0, 0, 800, 600));
        using var session = new DockDesktopSession(_ => true, (_, _, _) =>
        { Interlocked.Increment(ref calls); entered.SetResult(); release.Wait(); return new(Guid.NewGuid(), target, [], null, 800, 600, DateTimeOffset.UtcNow); }, (_, _, _, _) => "Never");
        try
        {
            session.Allow("coding", target, true, true); var read = session.ReadAsync("coding", false, default);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
            await Assert.ThrowsAsync<InvalidOperationException>(() => session.ReadAsync("coding", false, default));
            Assert.Equal(1, calls); session.Stop(); await Assert.ThrowsAnyAsync<OperationCanceledException>(() => read);
        }
        finally { release.Set(); }
    }

    [Fact]
    public async Task OwnedDialogReadsReturnToTheRootAndRejectUnrelatedWindows()
    {
        var root = new DesktopTarget(1, 2, "Mail", "Fixture", new Rect(0, 0, 800, 600));
        var dialog = root with { Handle = 3, Title = "Compose" };
        var unrelated = root with { Handle = 4, Title = "Unrelated" };
        var current = dialog; var anchors = new List<long>();
        using var session = new DockDesktopSession(_ => true, (anchor, _, _) =>
        {
            anchors.Add(anchor.Handle);
            return new(Guid.NewGuid(), current, [], null, 800, 600, DateTimeOffset.UtcNow);
        }, (_, _, _, _) => "Never", withinScope: (anchor, target) => anchor.Handle == root.Handle &&
            target.ProcessId == root.ProcessId && (target.Handle == root.Handle || target.Handle == dialog.Handle));
        session.Allow("coding", root, true, true);
        Assert.Equal(dialog, (await session.ReadAsync("coding", false, default)).Target);
        current = root;
        Assert.Equal(root, (await session.ReadAsync("coding", false, default)).Target);
        current = unrelated;
        await Assert.ThrowsAsync<InvalidOperationException>(() => session.ReadAsync("coding", false, default));
        Assert.All(anchors, handle => Assert.Equal(root.Handle, handle)); Assert.Equal(root, session.Root);
    }
}
