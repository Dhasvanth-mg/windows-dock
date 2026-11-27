using System.IO;
using System.Text.Json;
using Xunit;

namespace WindowsDock.Tests;

[Collection("DockData")]
public sealed class PodsTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "dock-pods-" + Guid.NewGuid().ToString("N"));
    public PodsTests() => DockData.RootOverride = root;
    public void Dispose()
    {
        DockData.RootOverride = null;
        if (Directory.Exists(root)) Directory.Delete(root, true);
    }

    private static void Apply(PodsState state, string json, string channel = "main")
    {
        using var document = JsonDocument.Parse(json);
        state.Apply(channel, document.RootElement);
    }

    [Fact]
    public void BatteryAndEarEventsMergeWithoutDroppingListeningState()
    {
        var state = new PodsState();
        Apply(state, """{"type":"init","attached":"AA:BB","state":{"listeningMode":"adaptive","ear":{"left":"inEar"}}}""");
        Apply(state, """{"type":"battery","battery":{"left":{"pct":37,"charging":false},"right":null}}""");
        Apply(state, """{"type":"ear","ear":{"left":"out","right":"inEar"}}""");
        Assert.Equal("adaptive", PodsState.String(PodsState.Property(state.State, "listeningMode")));
        Assert.Equal(37, PodsState.Number(PodsState.Property(PodsState.Property(PodsState.Property(state.State, "battery"), "left"), "pct")));
        Assert.Equal("out", PodsState.String(PodsState.Property(PodsState.Property(state.State, "ear"), "left")));
    }

    [Fact]
    public void ChangingAttachedPairDiscardsThePreviousPairsLiveReadings()
    {
        var state = new PodsState();
        Apply(state, """{"type":"init","attached":"first","state":{"heartRateBpm":72}}""");
        Apply(state, """{"type":"devices","attached":"second","devices":[]}""");
        Assert.Equal("second", state.Attached);
        Assert.Equal(JsonValueKind.Undefined, state.State.ValueKind);
    }

    [Fact]
    public void PerPairHostSettingsDoNotChangeAnotherPair()
    {
        var state = new PodsState();
        Apply(state, """{"type":"init","devices":[{"id":"first","host":{"lowLatency":false}},{"id":"second","host":{"lowLatency":false}}]}""");
        Apply(state, """{"type":"hostSettings","id":"second","host":{"lowLatency":true}}""");
        Assert.False(PodsState.Bool(PodsState.Property(PodsState.Property(state.Devices[0], "host"), "lowLatency")));
        Assert.True(PodsState.Bool(PodsState.Property(PodsState.Property(state.Devices[1], "host"), "lowLatency")));
    }

    [Fact]
    public void SettingsAndMicConfigEventsUseTheirActualProtocolEnvelopes()
    {
        var state = new PodsState();
        Apply(state, """{"type":"init","state":{"toneVolume":30}}""");
        Apply(state, """{"type":"settings","settings":{"earDetection":true}}""");
        Apply(state, """{"type":"micConfig","config":{"models":{"wideSpectrum":"raw"}}}""");
        Apply(state, """{"type":"mic","status":"live"}""");
        Assert.Equal(30, PodsState.Number(PodsState.Property(state.State, "toneVolume")));
        Assert.True(PodsState.Bool(PodsState.Property(state.State, "earDetection")));
        Assert.Equal("live", PodsState.String(state.Get("mic")));
        Assert.Equal("raw", PodsState.String(PodsState.Property(PodsState.Property(state.Get("micConfig"), "models"), "wideSpectrum")));
    }

    [Fact]
    public void PopupInitializationCannotReplaceTheMainDeviceState()
    {
        var state = new PodsState();
        Apply(state, """{"type":"init","attached":"first","devices":[{"id":"first"}]}""");
        Apply(state, """{"type":"init","offers":[{"id":"nearby"}]}""", "popup");
        Assert.Equal("first", state.Attached);
        Assert.Single(state.Devices);
        Assert.Single(PodsState.Array(state.Get("offers")));
    }

    [Fact]
    public void MonitoringIsOffByDefaultAndPreferencesAndFavoritesSurviveReload()
    {
        Assert.False(DockPods.Load().Monitor);
        DockPods.Save(new(Monitor: true, Nearby: false, Selected: "pair"));
        Assert.True(DockPods.Load().Monitor);
        Assert.False(DockPods.Load().Nearby);
        Assert.Equal("pair", DockPods.Load().Selected);
        DockWidgetLayout.Pin("airpods");
        Assert.Equal("airpods", DockWidgetLayout.Load().Pinned);
        Assert.Contains("airpods", DockWidgetLayout.Export());
    }

    [Fact]
    public void SetupDoesNotTreatAnArbitraryDirectoryAsAnInstalledEngine()
    {
        var directory = Path.Combine(root, "empty-engine");
        Directory.CreateDirectory(directory);
        var found = DockPods.FindEngine(new(Engine: directory));
        Assert.NotEqual(directory, found);
        File.WriteAllBytes(Path.Combine(directory, "wpods_native.dll"), [1]);
        Assert.Equal(directory, DockPods.FindEngine(new(Engine: directory)));
    }

    [Fact]
    public void MicStageProgressCannotReplaceDeviceStateAndKeepsSlotsSeparate()
    {
        var state = new PodsState();
        Apply(state, """{"type":"init","state":{"listeningMode":"adaptive","ready":true}}""");
        Apply(state, """{"type":"micStage","slot":"mode","id":"dpdfnet8","state":"loading"}""");
        Apply(state, """{"type":"micStage","slot":"enhancement","id":"clearAuto","state":"ready"}""");
        Assert.Equal("adaptive", PodsState.String(PodsState.Property(state.State, "listeningMode")));
        Assert.True(PodsState.Bool(PodsState.Property(state.State, "ready")));
        Assert.Equal("loading", PodsState.String(PodsState.Property(state.Get("micStage-mode"), "state")));
        Assert.Equal("ready", PodsState.String(PodsState.Property(state.Get("micStage-enhancement"), "state")));
    }

    [Fact]
    public void ProviderErrorUsesTheReportedPairAndCodeWithoutLeakingTemplatePlaceholders()
    {
        var state = new PodsState();
        Apply(state, """{"type":"init","labels":{"toast.noResponse":"{name} did not respond ({code})."},"devices":[{"id":"pair","name":"Travel Pods"}]}""");
        Apply(state, """{"type":"toast","toast":"noResponse","device":"pair","code":"T1"}""");
        Assert.Equal("Travel Pods did not respond (T1).", state.Notice);
    }

    [Fact]
    public void ResetRemovesCapabilitiesAndLanguageDataFromThePreviousBackend()
    {
        var state = new PodsState();
        Apply(state, """{"type":"init","labels":{"nc.off":"Off"},"state":{"caps":["hearingAid"]}}""");
        Assert.True(state.Initialized);
        state.Clear("Disconnected");
        Assert.False(state.Initialized);
        Assert.Equal("Disconnected", state.Error);
        Assert.Equal("Fallback", state.Label("nc.off", "Fallback"));
        Assert.Equal(JsonValueKind.Undefined, state.State.ValueKind);
    }
}
