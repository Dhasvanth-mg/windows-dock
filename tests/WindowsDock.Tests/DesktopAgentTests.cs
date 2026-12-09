using System.Text.Json;
using System.Windows;
using Xunit;

namespace WindowsDock.Tests;

[Collection("DockData")]
public sealed class DesktopAgentTests
{
    private static readonly DesktopTarget Window = new(123, 42, "Test document", "Fixture", new Rect(30, 40, 800, 600));
    private static JsonElement Args(object value) => JsonSerializer.SerializeToElement(value);
    private sealed class Backend : IDisposable
    {
        internal DateTimeOffset Now = DateTimeOffset.UtcNow;
        internal DesktopTarget Target = Window;
        internal int Executed;
        internal bool ImageRequested;
        internal DockDesktopSession Session;
        internal Backend()
        {
            Session = new(target => target == Target, (target, image, token) =>
            {
                token.ThrowIfCancellationRequested(); ImageRequested = image;
                return new(Guid.NewGuid(), Target,
                    [new("e0", "Document", "ControlType.Edit", new Rect(10, 10, 100, 30), false, true, false),
                     new("e1", "Save", "ControlType.Button", new Rect(10, 80, 100, 30), true, false, false)],
                    image ? new("window.png", "image/png", [1, 2, 3]) : null, 800, 600, Now);
            }, (_, _, _, token) => { token.ThrowIfCancellationRequested(); Interlocked.Increment(ref Executed); return "Applied"; }, () => Now);
        }
        internal DockAction Plan(DesktopObservation read) => Session.Plan("screen_set_text", Args(new { observation = read.Id, element = "e0", text = "Revision" }), "coding");
        public void Dispose() => Session.Dispose();
    }

    [Fact]
    public async Task AGrantIsExplicitRoleScopedAndReviewDoesNotExecute()
    {
        using var app = new Backend();
        await Assert.ThrowsAsync<InvalidOperationException>(() => app.Session.ReadAsync("coding", true, default));
        Assert.Contains("off", app.Session.Prompt("coding"));
        app.Session.Allow("coding", Window);
        Assert.True(app.Session.Allows("coding")); Assert.False(app.Session.Allows("casual"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => app.Session.ReadAsync("research", false, default));
        Assert.Throws<ArgumentException>(() => app.Plan(new(Guid.NewGuid(), Window, [], null, 800, 600, app.Now)));
        var read = await app.Session.ReadAsync("coding", true, default);
        var action = app.Plan(read);
        Assert.Contains("Revision", action.Preview); Assert.Equal(0, app.Executed);
        Assert.DoesNotContain("Handle", DockDesktopSession.Describe(read));
        Assert.Equal("Applied", await action.Execute(default)); Assert.Equal(1, app.Executed);
    }

    [Theory]
    [InlineData("stop")]
    [InlineData("retarget")]
    [InlineData("expired")]
    [InlineData("moved")]
    [InlineData("new-read")]
    public async Task PendingActionsCannotOutliveTheirGrantOrObservation(string change)
    {
        using var app = new Backend(); app.Session.Allow("coding", Window);
        var read = await app.Session.ReadAsync("coding", false, default); var action = app.Plan(read);
        switch (change)
        {
            case "stop": app.Session.Stop(); break;
            case "retarget": app.Session.Allow("coding", Window); break;
            case "expired": app.Now = app.Now.AddMinutes(16); break;
            case "moved": app.Target = Window with { Bounds = new Rect(100, 100, 800, 600) }; break;
            case "new-read": await app.Session.ReadAsync("coding", false, default); break;
        }
        await Assert.ThrowsAsync<InvalidOperationException>(() => action.Execute(default)); Assert.Equal(0, app.Executed);
    }

    [Fact]
    public async Task AReadRefreshesAMovedWindowButOldObservationsExpire()
    {
        using var app = new Backend(); app.Session.Allow("coding", Window);
        var old = await app.Session.ReadAsync("coding", false, default);
        app.Target = Window with { Bounds = new Rect(200, 100, 1000, 700), Title = "Next document" };
        var fresh = await app.Session.ReadAsync("coding", false, default);
        Assert.Equal(app.Target, app.Session.Target);
        Assert.Throws<ArgumentException>(() => app.Plan(old));
        app.Now = app.Now.AddSeconds(61);
        Assert.Throws<ArgumentException>(() => app.Plan(fresh));
    }

    [Fact]
    public async Task StoppingAccessCancelsAnInProgressRead()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var session = new DockDesktopSession(_ => true, (target, _, token) =>
        {
            entered.SetResult(); token.WaitHandle.WaitOne(); token.ThrowIfCancellationRequested();
            throw new InvalidOperationException("Should not finish");
        }, (_, _, _, _) => "Should not act");
        session.Allow("coding", Window);
        var read = session.ReadAsync("coding", false, default);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(3)); session.Stop();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => read);
        Assert.Null(session.Target);
    }

    [Fact]
    public async Task StoppingAccessCancelsAnInProgressAction()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var app = new Backend(); var read = new DesktopObservation(Guid.NewGuid(), Window,
            [new("e0", "Save", "Button", new Rect(0, 0, 30, 30), true, false, false)], null, 800, 600, app.Now);
        using var session = new DockDesktopSession(_ => true, (_, _, _) => read, (_, _, _, token) =>
        { entered.SetResult(); token.WaitHandle.WaitOne(); token.ThrowIfCancellationRequested(); return "Never"; });
        session.Allow("coding", Window); await session.ReadAsync("coding", false, default);
        var action = session.Plan("screen_invoke", Args(new { observation = read.Id, element = "e0" }), "coding");
        var execution = action.Execute(default); await entered.Task.WaitAsync(TimeSpan.FromSeconds(3)); session.Stop();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => execution);
    }

    [Theory]
    [InlineData("screen_click", "{\"x\":800,\"y\":0}")]
    [InlineData("screen_click", "{\"x\":0,\"y\":0,\"button\":\"middle\"}")]
    [InlineData("screen_scroll", "{\"x\":0,\"y\":0,\"steps\":7}")]
    [InlineData("screen_drag", "{\"from_x\":0,\"from_y\":0,\"to_x\":-1,\"to_y\":20}")]
    [InlineData("screen_invoke", "{\"element\":\"e0\"}")]
    [InlineData("screen_toggle", "{\"element\":\"e1\"}")]
    public async Task ScreenActionsValidateCoordinatesAndCapabilities(string name, string json)
    {
        using var app = new Backend(); app.Session.Allow("coding", Window);
        var read = await app.Session.ReadAsync("coding", false, default);
        using var args = JsonDocument.Parse(json);
        Assert.Throws<ArgumentException>(() => DockDesktopSession.ValidateAction(read, name, args.RootElement));
        Assert.Equal(0, app.Executed);
    }

    [Theory]
    [InlineData("WIN+R")]
    [InlineData("ALT+TAB")]
    [InlineData("ALT+ESC")]
    [InlineData("CTRL+SHIFT+ESC")]
    [InlineData("CTRL+ESC")]
    [InlineData("CTRL+ALT+DELETE")]
    [InlineData("CTRL+CTRL+A")]
    public void SystemShortcutsAreNotAppInput(string shortcut) => Assert.Throws<ArgumentException>(() => DockDesktopNative.Keys(shortcut));

    [Fact]
    public void InputPreservesWhitespaceAndCanClearAField()
    {
        Assert.Equal("  first\n\tlast  ", DockDesktopSession.InputText(Args(new { text = "  first\r\n\tlast  " })));
        Assert.Equal("", DockDesktopSession.InputText(Args(new { text = "" })));
        Assert.Throws<ArgumentException>(() => DockDesktopSession.InputText(Args(new { text = "a\0b" })));
        Assert.Equal(new ushort[] { 17, 65 }, DockDesktopNative.Keys("CTRL+A"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AModelReceivesTheSharedWindowThenProposesAnAction(bool images)
    {
        using var app = new Backend(); app.Session.Allow("coding", Window);
        var sentImages = new Dictionary<int, ChatMedia>(); var calls = 0;
        var reply = await DockAssistantTurn.RunAsync("coding", "Test", [(true, "Rename the document")],
            (instructions, messages, _) =>
            {
                Assert.Contains("screen_read", instructions); calls++;
                if (calls == 1) return Task.FromResult("{\"dock\":\"read\",\"tool\":\"screen_read\"}");
                using var result = JsonDocument.Parse(messages[^1].Text);
                using var observation = JsonDocument.Parse(result.RootElement.GetProperty("toolResult").GetString()!);
                Assert.Equal(images, observation.RootElement.GetProperty("has_image").GetBoolean());
                if (images) Assert.Contains(messages.Count - 1, sentImages.Keys); else Assert.Empty(sentImages);
                return Task.FromResult(JsonSerializer.Serialize(new { dock = "apply", actions = new[] {
                    new { name = "screen_set_text", args = new { observation = observation.RootElement.GetProperty("observation").GetString(), element = "e0", text = "New name" } } } }));
            }, _ => { }, default, desktop: app.Session, screenImage: images ? (index, picture) => sentImages[index] = picture : null);
        Assert.Equal(2, calls); Assert.Equal(images, app.ImageRequested); Assert.Equal(0, app.Executed);
        await Assert.Single(reply.Actions).Execute(default); Assert.Equal(1, app.Executed);
        Assert.Throws<ArgumentException>(() => DockActions.Plan("screen_type", Args(new { text = "Forbidden" })));
    }
}
