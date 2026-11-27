using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using WPods.Audio;
using WPods.Core;
using WPods.Nearby;
using WPods.Ui;

namespace WPods;

internal static class EngineAssets
{
    internal static string Directory { get; set; } = AppContext.BaseDirectory;
}

internal static class Program
{
    public static event Action? ActivationRequested { add { } remove { } }
    private static readonly HashSet<string> Commands = new(StringComparer.Ordinal)
    {
        "ready", "connect", "cancel", "disconnect", "reconnect", "setListeningMode", "setToggle", "setHeartRate",
        "setHearingAid", "setMediaAssist", "setMicSide", "setPressSpeed", "setHoldDuration", "setToneVolume",
        "setHostSetting", "setStemModes", "setMicModes", "setMicModel", "setEnhancement", "setMixerSource",
        "setMixerVolume", "previewMixerVolume", "setMixerEnabled", "setMixerFilter", "setHotkey", "recordHotkey",
        "setHotkeySounds", "setLanguage", "setTheme", "setAccent", "retryBluetooth", "getStarted",
        "popupConnect", "popupCancel", "popupDismiss", "setAutoUpdate", "checkUpdate", "updateNow"
    };

    [STAThread]
    private static int Main(string[] args)
    {
        Console.InputEncoding = new UTF8Encoding(false);
        Console.OutputEncoding = new UTF8Encoding(false);
        if (args is ["--diagnose"])
        {
            BridgeOutput.Write("host", JsonSerializer.Serialize(new { type = "diagnostic", version = "0.4.4",
                browser = false, commands = Commands.Order().ToArray(), models = MicCatalog.Standard.Length + MicCatalog.VoiceIsolation.Length + MicCatalog.WideSpectrum.Length }));
            return 0;
        }
        if (args is not ["--engine", var engine, "--data", var data]) return 2;
        using var owner = new Mutex(true, @"Local\WPods", out var ownsBackend);
        if (!ownsBackend)
        {
            BridgeOutput.Write("host", JsonSerializer.Serialize(new { type = "failure", text = "Quit the WPods tray app before using dock AirPods controls. Its Bluetooth bridge service can stay running." }));
            return 1;
        }
        try
        {
            EngineAssets.Directory = Path.GetFullPath(engine);
            NativeLibrary.SetDllImportResolver(Assembly.GetExecutingAssembly(), (name, assembly, path) =>
            {
                var file = Path.Combine(EngineAssets.Directory, name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ? name : name + ".dll");
                return File.Exists(file) ? NativeLibrary.Load(file, assembly, DllImportSearchPath.UseDllDirectoryForDependencies) : 0;
            });
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var locales = Localization.Load(Path.Combine(AppContext.BaseDirectory, "Pods", "locales"))
                ?? throw new IOException("AirPods language files are missing. Reinstall the dock package.");
            var firstUse = !File.Exists(Path.Combine(data, "settings.json"));
            var settings = new SettingsStore(Path.GetFullPath(data), Path.Combine(data, "unused-legacy.jsonl"));
            if (firstUse)
            {
                settings.SetMic(MicConfig.Default with { Models = new Dictionary<MicMode, string>(MicConfig.Default.Models)
                {
                    [MicMode.VoiceIsolation] = "dfn3-residual",
                    [MicMode.WideSpectrum] = "raw"
                } });
            }
            var connections = new ConnectionManager(settings);
            var mic = new MicPipeline(connections);
            var keepAlive = new LowLatencyKeepAlive(connections);
            var ducker = new ConversationDucker(connections, mic);
            var mixer = new Mixer(connections, mic);
            _ = new EarPause(connections);
            var nearby = new NearbyService(connections);
            nearby.CaseOpened += connections.OnCaseOpened;
            var app = new TrayApp(settings, connections, nearby, mic, keepAlive, ducker, mixer, locales, startHidden: false);
            using var defaultOutput = new DefaultOutputWatcher(connections);
            var context = SynchronizationContext.Current!;
            _ = Task.Run(async () =>
            {
                try
                {
                    while (await Console.In.ReadLineAsync() is { } line)
                    {
                        if (line.Length > 32768) throw new IOException("AirPods command exceeds the transport limit.");
                        using var document = JsonDocument.Parse(line);
                        var root = document.RootElement;
                        var message = root.GetProperty("message").Deserialize(PageJson.Default.PageMessage);
                        if (message == null || !Commands.Contains(message.Type)) continue;
                        var channel = root.GetProperty("channel").GetString();
                        context.Post(_ => (channel == "popup" ? WebPane.Popup : WebPane.Main)?.Dispatch(message), null);
                    }
                }
                catch (Exception error) when (error is IOException or JsonException or InvalidOperationException)
                {
                    BridgeOutput.Notify("AirPods connection closed: " + error.Message);
                }
                finally { app.StopFromDock(); }
            });
            connections.Start();
            nearby.Start();
            Application.Run(app);
            Log.Flush();
            return 0;
        }
        catch (Exception error)
        {
            BridgeOutput.Write("host", JsonSerializer.Serialize(new { type = "failure", text = error.GetBaseException().Message }));
            return 1;
        }
    }
}
