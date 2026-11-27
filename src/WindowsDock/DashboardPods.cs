using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WindowsDock;

public partial class DashboardWindow
{
    private sealed record PodsChoice(string Id, string Label) { public override string ToString() => Label; }

    private void ShowPodsWidget()
    {
        var (window, content, cancellation) = CreateDockPanel("AirPods", "", 540, 0xE7F6, accent, widget: true, height: 600);
        podsWidgetWindow = window;
        podsWidgetBody = content;
        window.Closed += (_, _) => { if (podsWidgetWindow == window) { podsWidgetWindow = null; podsWidgetBody = null; } };
        BuildPods(content, cancellation);
        window.Show();
    }

    private void BuildPods(StackPanel content, CancellationToken cancellation)
    {
        var tab = DockPods.FindEngine(DockPods.Load()) == null ? "Setup" : "Device";
        var mounted = false;
        var selected = DockPods.Load().Selected;
        var status = Text("", 12, AssistantSecondary);
        status.TextWrapping = TextWrapping.Wrap;
        var header = new StackPanel();
        var tabsRow = new WrapPanel { Margin = new Thickness(0, 8, 0, 12) };
        var body = new StackPanel();
        content.Children.Add(header);
        content.Children.Add(status);
        content.Children.Add(tabsRow);
        content.Children.Add(body);
        foreach (var name in new[] { "Device", "Microphone", "Mixer", "Shortcuts", "Setup" })
        {
            var choice = name;
            var button = QuietButton(name, () => { tab = choice; Render(); });
            button.Tag = choice;
            button.Margin = new Thickness(0, 0, 16, 0);
            tabsRow.Children.Add(button);
        }
        content.Loaded += (_, _) => Mount();
        content.IsVisibleChanged += (_, _) => Mount();
        content.IsHitTestVisibleChanged += (_, _) => Mount();
        content.Unloaded += (_, _) => Unmount();
        content.LostKeyboardFocus += (_, _) => Dispatcher.InvokeAsync(Render);
        cancellation.Register(() => Dispatcher.InvokeAsync(Unmount));
        Render();

        void Mount()
        {
            if (cancellation.IsCancellationRequested || !content.IsLoaded || !content.IsVisible || !content.IsHitTestVisible || preparing)
            { Unmount(); return; }
            if (mounted) return;
            mounted = true;
            podsViews.Add(Render);
            _ = StartPodsAsync();
        }
        void Unmount()
        {
            if (!mounted) return;
            mounted = false;
            podsViews.Remove(Render);
            SetPodsRecording(false);
            ReleasePodsIfUnused();
        }
        void Render()
        {
            if (cancellation.IsCancellationRequested || content.IsMouseCaptureWithin ||
                Keyboard.FocusedElement is TextBox input && input.IsDescendantOf(content) ||
                Keyboard.FocusedElement is ComboBox picker && picker.IsDropDownOpen) return;
            header.Children.Clear();
            body.Children.Clear();
            foreach (Button button in tabsRow.Children)
            {
                var active = (string)button.Tag == tab;
                button.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
                button.Foreground = active ? AssistantInk : AssistantSecondary;
            }
            var devices = podsState.Devices;
            if (!devices.Any(device => S(device, "id") == selected)) selected = podsState.Attached ?? devices.Select(device => S(device, "id")).FirstOrDefault();
            var device = devices.FirstOrDefault(item => S(item, "id") == selected);
            var connected = selected != null && selected == podsState.Attached;
            if (devices.Length > 0)
            {
                var choices = devices.Select(item => new PodsChoice(S(item, "id")!, (S(item, "name") ?? "AirPods") + " · " +
                    (S(item, "conn") == "connected" ? "Connected" : S(item, "conn") == "elsewhere" ? "On another device" : "Available"))).ToArray();
                var choose = new ComboBox { ItemsSource = choices, SelectedItem = choices.FirstOrDefault(item => item.Id == selected), Margin = new Thickness(0, 0, 0, 8) };
                AutomationProperties.SetName(choose, "AirPods device");
                choose.SelectionChanged += (_, _) =>
                {
                    if (choose.SelectedItem is not PodsChoice item) return;
                    selected = item.Id;
                    DockPods.Save(DockPods.Load() with { Selected = selected });
                    Render();
                };
                header.Children.Add(choose);
                var actions = new WrapPanel();
                foreach (var action in connected ? new[] { "disconnect", "reconnect" } : new[] { "connect" })
                {
                    var command = action;
                    actions.Children.Add(ActionButton(L("home." + action, char.ToUpperInvariant(action[0]) + action[1..]),
                        () => _ = SendPodsAsync(new { type = command, id = selected })));
                }
                if (S(device, "conn") is "connecting" or "reconnecting")
                    actions.Children.Add(QuietButton("Cancel", () => _ = SendPodsAsync(new { type = "cancel", id = selected })));
                header.Children.Add(actions);
            }
            status.Text = podsState.Error ?? (podsState.Notice is { } notice ? L("toast." + notice, notice) :
                podsState.Initialized ? "" : DockPods.FindEngine(DockPods.Load()) == null ? "Set up the Bluetooth bridge to enable AirPods controls." : "Connecting to AirPods backend…");
            status.Margin = new Thickness(0, status.Text.Length == 0 ? 0 : 8, 0, 0);
            switch (tab)
            {
                case "Device": DevicePage(device, connected); break;
                case "Microphone": MicrophonePage(device, connected); break;
                case "Mixer": MixerPage(); break;
                case "Shortcuts": ShortcutsPage(); break;
                default: SetupPage(); break;
            }
        }
        string L(string key, string fallback) => podsState.Label(key, fallback);
        static string? S(JsonElement value, string name) => PodsState.String(PodsState.Property(value, name));
        static bool? B(JsonElement value, string name) => PodsState.Bool(PodsState.Property(value, name));
        static int? N(JsonElement value, string name) => PodsState.Number(PodsState.Property(value, name));
        void Note(string text) { var note = Text(text, 12, AssistantSecondary); note.TextWrapping = TextWrapping.Wrap; note.Margin = new Thickness(0, 4, 0, 10); body.Children.Add(note); }
        void Section(string label) { var title = Text(label, 13, AssistantInk, true); title.Margin = new Thickness(0, 12, 0, 8); body.Children.Add(title); }
        void Toggle(string label, bool value, Action<bool> change, bool enabled = true)
        {
            var check = new CheckBox { Content = label, IsChecked = value, IsEnabled = enabled, Margin = new Thickness(0, 4, 0, 6) };
            AutomationProperties.SetName(check, label);
            check.Click += (_, _) => change(check.IsChecked == true);
            body.Children.Add(check);
        }
        void Select(string label, IEnumerable<PodsChoice> items, string? current, Action<string> change, bool enabled = true)
        {
            var choices = items.ToArray();
            body.Children.Add(Text(label, 12, AssistantSecondary));
            var picker = new ComboBox { ItemsSource = choices, SelectedItem = choices.FirstOrDefault(item => item.Id == current),
                IsEnabled = enabled && choices.Length > 0, Margin = new Thickness(0, 4, 0, 10) };
            AutomationProperties.SetName(picker, label);
            picker.SelectionChanged += (_, _) => { if (picker.SelectedItem is PodsChoice chosen) change(chosen.Id); };
            body.Children.Add(picker);
        }
        void Range(string label, int value, int minimum, int maximum, Action<int> change, bool enabled = true)
        {
            var title = Text(label + " · " + value + "%", 12, AssistantSecondary);
            body.Children.Add(title);
            var slider = new Slider { Minimum = minimum, Maximum = maximum, Value = Math.Clamp(value, minimum, maximum),
                IsEnabled = enabled, Margin = new Thickness(0, 6, 0, 12), TickFrequency = 1, IsSnapToTickEnabled = true };
            AutomationProperties.SetName(slider, label);
            var sent = value;
            slider.ValueChanged += (_, _) => title.Text = label + " · " + (int)slider.Value + "%";
            void Commit() { var next = (int)slider.Value; if (next != sent) { sent = next; change(next); } }
            slider.PreviewMouseLeftButtonUp += (_, _) => Commit();
            slider.KeyUp += (_, _) => Commit();
            slider.LostKeyboardFocus += (_, _) => Commit();
            body.Children.Add(slider);
        }
        IEnumerable<PodsChoice> Modes(bool adaptive) => new[] { "off", "transparency", "noiseCancellation", "adaptive" }
            .Where(mode => adaptive || mode != "adaptive").Select(mode => new PodsChoice(mode, L("nc." + mode, mode)));

        void DevicePage(JsonElement device, bool connected)
        {
            if (device.ValueKind != JsonValueKind.Object)
            {
                Section("Your AirPods");
                Note("Pair your AirPods in Windows, then open the case near this PC. Connect once to enable nearby detection.");
                body.Children.Add(ActionButton("Pair new AirPods", PairGuide));
                body.Children.Add(QuietButton("Setup and diagnostics", () => { tab = "Setup"; Render(); }));
                return;
            }
            var state = connected ? podsState.State : PodsState.Property(device, "saved");
            var reportedCaps = connected ? PodsState.Property(state, "caps") : default;
            var caps = PodsState.Array(reportedCaps.ValueKind == JsonValueKind.Array ? reportedCaps : PodsState.Property(device, "caps")).Select(PodsState.String).ToHashSet();
            var battery = connected ? PodsState.Property(state, "battery") : PodsState.Property(device, "batteries");
            if (connected && B(state, "ready") != true) Note("Reading the current device settings…");
            connected = connected && B(state, "ready") == true;
            var batteries = caps.Contains("singleBattery") ? Columns(1) : Columns(1, 1, 1);
            var parts = caps.Contains("singleBattery") ? new[] { "headphone" } : new[] { "left", "right", "case" };
            for (var index = 0; index < parts.Length; index++)
            {
                var part = parts[index];
                var reading = PodsState.Property(battery, part);
                var percent = N(reading, "pct");
                var block = new StackPanel { Margin = new Thickness(0, 14, 12, 12) };
                block.Children.Add(Text(part == "headphone" ? "Headphones" : char.ToUpperInvariant(part[0]) + part[1..], 12, AssistantSecondary));
                block.Children.Add(Text(percent is { } number ? number + "%" : "Unknown", 22, AssistantInk, true));
                if (percent is { } charge) block.Children.Add(new Border { Background = AssistantRule, Height = 4, Width = 70,
                    HorizontalAlignment = HorizontalAlignment.Left, Child = new Border { Background = B(reading, "charging") == true ? good : AssistantInk,
                        Width = 70 * charge / 100d, HorizontalAlignment = HorizontalAlignment.Left } });
                var ear = S(PodsState.Property(state, "ear"), part);
                block.Children.Add(Text(B(reading, "charging") == true ? "Charging" : ear switch
                { "inEar" => "In ear", "inCase" => "In case", "out" => "Out of ear", "disconnected" => "Disconnected", _ => "" }, 11, AssistantSecondary));
                Grid.SetColumn(block, index);
                batteries.Children.Add(block);
            }
            body.Children.Add(batteries);
            if (caps.Contains("listeningMode"))
                Select(L("nc.title", "Noise control"), Modes(caps.Contains("adaptive")), S(state, "listeningMode"),
                    mode => _ = SendPodsAsync(new { type = "setListeningMode", mode }), connected);
            foreach (var (name, label) in new[] { ("earDetection", "Pause when removed"), ("conversationAwareness", "Conversation awareness"),
                ("personalizedVolume", "Personalized volume"), ("oneBudAnc", "Noise cancellation with one AirPod"), ("allowOff", "Allow Off in listening modes") })
            {
                if (!caps.Contains(name)) continue;
                var setting = name;
                Toggle(label, B(state, name) == true, value => _ = SendPodsAsync(new { type = "setToggle", name = setting, value }), connected);
            }
            if (caps.Contains("conversationAwareness")) Range("Lower media to", N(PodsState.Property(device, "host"), "duckPercent") ?? 30, 10, 90,
                value => _ = SendPodsAsync(new { type = "setHostSetting", id = selected, name = "duckPercent", value }), connected);
            if (caps.Contains("hearingAid"))
            {
                Section("Hearing assistance");
                Note("Uses hearing settings configured on your iPhone or iPad. Hearing Aid works in Transparency mode.");
                Toggle("Hearing Aid", B(state, "hearingAidEnabled") == true, value => _ = SendPodsAsync(new { type = "setHearingAid", value }), connected && B(state, "hearingAidEnrolled") == true && S(state, "listeningMode") == "transparency");
            }
            if (caps.Contains("mediaAssist")) foreach (var kind in new[] { "calls", "media" })
            {
                var setting = kind;
                Toggle("Media Assist for " + kind, B(state, kind == "calls" ? "mediaAssistCalls" : "mediaAssistMedia") == true,
                    value => _ = SendPodsAsync(new { type = "setMediaAssist", name = setting, value }), connected && B(state, "hearingAidEnrolled") == true);
            }
            if (caps.Contains("heartRate"))
            {
                Section("Heart rate");
                Note(N(state, "heartRateBpm") is { } bpm ? bpm + " BPM" : "No sensor reading");
                Toggle("Read heart rate", S(state, "heartRate") is "streaming" or "starting" or "noReading",
                    value => _ = SendPodsAsync(new { type = "setHeartRate", value }), connected);
            }
            Section("Press controls");
            if (caps.Contains("pressSpeed")) Select("Double-press speed", new[] { "default", "slower", "slowest" }.Select(id => new PodsChoice(id, id)), S(state, "pressSpeed"),
                value => _ = SendPodsAsync(new { type = "setPressSpeed", value }), connected);
            if (caps.Contains("holdDuration")) Select("Press-and-hold duration", new[] { "default", "shorter", "shortest" }.Select(id => new PodsChoice(id, id)), S(state, "holdDuration"),
                value => _ = SendPodsAsync(new { type = "setHoldDuration", value }), connected);
            if (caps.Contains("toneVolume")) Range("Tone volume", N(state, "toneVolume") ?? 50, 15, 100,
                value => _ = SendPodsAsync(new { type = "setToneVolume", value }), connected);
            if (caps.Contains("listeningMode"))
            {
                Section("Press and hold cycles through");
                var modes = PodsState.Array(PodsState.Property(device, "stemModes")).Select(PodsState.String).Where(id => id != null).Cast<string>().ToHashSet();
                foreach (var choice in Modes(caps.Contains("adaptive")))
                {
                    var mode = choice.Id;
                    Toggle(choice.Label, modes.Contains(mode), value =>
                    {
                        var proposed = new HashSet<string>(modes);
                        if (value) proposed.Add(mode); else proposed.Remove(mode);
                        if (proposed.Count < 2) { podsState.Fail("Choose at least two listening modes."); Render(); return; }
                        _ = SendPodsAsync(new { type = "setStemModes", id = selected, modes = proposed.ToArray() });
                    }, connected);
                }
            }
        }

        void MicrophonePage(JsonElement device, bool connected)
        {
            Section(L("mic.title", "Microphone"));
            var mic = PodsState.String(podsState.Get("mic")) ?? "notActive";
            Note(L("mic.status." + mic, mic));
            foreach (var slot in new[] { "mode", "enhancement" })
            {
                var stage = podsState.Get("micStage-" + slot);
                if (S(stage, "state") is "loading" or "failed")
                    Note((slot == "mode" ? "Mic model" : "Voice enhancement") + " · " + S(stage, "state"));
            }
            Note("Processing starts only when an app captures the microphone. Raw uses no suppression. Low latency options keep audio awake and use more power.");
            var host = PodsState.Property(device, "host");
            var config = podsState.Get("micConfig");
            var enabledModes = PodsState.Array(PodsState.Property(config, "modes")).Select(PodsState.String).Where(id => id != null).Cast<string>().ToHashSet();
            Select(L("mic.mode", "Mic mode"), enabledModes.Select(id => new PodsChoice(id, L("mic." + id, id))), S(host, "micMode"),
                value => _ = SendPodsAsync(new { type = "setHostSetting", id = selected, name = "micMode", value }), connected);
            var caps = PodsState.Array(PodsState.Property(device, "caps")).Select(PodsState.String).ToHashSet();
            if (connected && PodsState.Property(podsState.State, "caps").ValueKind == JsonValueKind.Array)
                caps = PodsState.Array(PodsState.Property(podsState.State, "caps")).Select(PodsState.String).ToHashSet();
            if (caps.Contains("micSide")) Select("Microphone side", new[] { "automatic", "left", "right" }.Select(id => new PodsChoice(id, id)), S(podsState.State, "micSide"),
                side => _ = SendPodsAsync(new { type = "setMicSide", side }), connected);
            foreach (var (name, label) in new[] { ("disableHandsFree", "Disable Hands-Free mode"), ("lowLatency", "Low audio latency"), ("lowLatencyMic", "Low microphone latency"), ("hdVoice", "HD voice (experimental)") })
            {
                if (name == "hdVoice" && !caps.Contains("hdVoice")) continue;
                if (name == "lowLatencyMic" && caps.Contains("noStereoMic") && B(host, "hdVoice") != true) continue;
                var setting = name;
                Toggle(label, B(host, name) == true, value => _ = SendPodsAsync(new { type = "setHostSetting", id = selected, name = setting, value }), connected);
            }
            foreach (var mode in new[] { "standard", "voiceIsolation", "wideSpectrum" })
            {
                var chosenMode = mode;
                Section(L("mic." + mode, mode));
                Toggle("Include in mic modes", enabledModes.Contains(mode), value =>
                {
                    var modes = new HashSet<string>(enabledModes);
                    if (value) modes.Add(chosenMode); else modes.Remove(chosenMode);
                    if (modes.Count == 0) { podsState.Fail("Keep at least one mic mode enabled."); Render(); return; }
                    _ = SendPodsAsync(new { type = "setMicModes", modes = modes.ToArray() });
                }, podsState.Initialized);
                Select("Processing model", ModelChoices(mode), S(PodsState.Property(config, "models"), mode),
                    name => _ = SendPodsAsync(new { type = "setMicModel", mode = chosenMode, name }), podsState.Initialized);
            }
            Select("Voice enhancement", new[] { new PodsChoice("", "Off") }.Concat(ModelChoices("enhancement")), S(config, "enhancement") ?? "",
                value => _ = SendPodsAsync(new { type = "setEnhancement", value = value.Length == 0 ? null : value }), podsState.Initialized);
        }
        IEnumerable<PodsChoice> ModelChoices(string kind) => PodsState.Array(PodsState.Property(podsState.Get("micCatalog"), kind)).Select(item =>
            new PodsChoice(S(item, "id")!, (S(item, "name") ?? "Model") + " · " + S(item, "weight") + " · " +
                PodsState.Property(item, "latencyMs").ToString() + " ms · " + N(item, "threads") + " thread(s)"));

        void MixerPage()
        {
            var mixer = podsState.Get("mixer");
            Note(L("mixer.note", "Hear selected inputs and outputs in your AirPods, each at its own volume, alongside Windows audio."));
            Toggle(L("mixer.enabled", "Play selected devices"), B(mixer, "enabled") == true,
                value => _ = SendPodsAsync(new { type = "setMixerEnabled", value }), podsState.Initialized);
            foreach (var name in new[] { "disconnected", "disabled" })
            {
                var setting = name;
                Toggle("Show " + name + " devices", B(mixer, name == "disabled" ? "hideDisabled" : "hideDisconnected") != true,
                    value => _ = SendPodsAsync(new { type = "setMixerFilter", name = setting, value }), podsState.Initialized);
            }
            foreach (var flow in new[] { "input", "output" })
            {
                Section(flow == "input" ? "Microphones and inputs" : "Audio outputs");
                var devices = PodsState.Array(PodsState.Property(mixer, "devices")).Where(item => S(item, "flow") == flow &&
                    (S(item, "state") == "active" || (S(item, "state") == "disabled" ? B(mixer, "hideDisabled") != true : B(mixer, "hideDisconnected") != true))).ToArray();
                foreach (var device in devices)
                {
                    var id = S(device, "id");
                    var name = S(device, "name") ?? "Audio device";
                    var active = S(device, "state") == "active";
                    Toggle(name + (active ? "" : " · " + S(device, "state")), B(device, "on") == true,
                        value => _ = SendPodsAsync(new { type = "setMixerSource", id, value }), active);
                    Range(name + " volume", N(device, "volume") ?? 100, 0, 100,
                        value => _ = SendPodsAsync(new { type = "setMixerVolume", id, value }), active);
                }
                if (devices.Length == 0) Note("No devices reported.");
            }
        }

        void ShortcutsPage()
        {
            var hotkeys = podsState.Get("hotkeys");
            Note("Select a shortcut and press your keys. Esc cancels, Backspace clears. Matching on/off shortcuts act as a toggle. Enable background monitoring to keep shortcuts available when this panel closes.");
            Toggle("Play confirmation sounds", B(hotkeys, "sounds") == true,
                value => _ = SendPodsAsync(new { type = "setHotkeySounds", value }), podsState.Initialized);
            var assigned = PodsState.Array(PodsState.Property(hotkeys, "items"));
            string[] actions = ["noise.cycle", "noise.off", "noise.transparency", "noise.adaptive", "noise.noiseCancellation",
                "mic.cycle", "mic.standard", "mic.voiceIsolation", "mic.wideSpectrum", "mixer.on", "mixer.off",
                "lowLatency.on", "lowLatency.off", "lowLatencyMic.on", "lowLatencyMic.off", "handsFree.on", "handsFree.off",
                "conversation.on", "conversation.off", "hearingAid.on", "hearingAid.off", "mediaAssist.on", "mediaAssist.off",
                "connection.on", "connection.off", "window.toggle"];
            foreach (var action in actions)
            {
                var name = action;
                var binding = assigned.FirstOrDefault(item => S(item, "action") == action);
                var mods = N(binding, "mods") ?? 0;
                var vk = N(binding, "vk") ?? 0;
                body.Children.Add(Text(action.Replace('.', ' '), 12, AssistantSecondary));
                var row = new DockPanel { Margin = new Thickness(0, 4, 0, 10) };
                var clear = QuietButton("Clear", () => _ = SendPodsAsync(new { type = "setHotkey", name, value = (object?)null }));
                DockPanel.SetDock(clear, Dock.Right);
                row.Children.Add(clear);
                var field = new TextBox { IsReadOnly = true, Text = vk == 0 ? "Unassigned" :
                    ((mods & 8) != 0 ? "Win+" : "") + ((mods & 2) != 0 ? "Ctrl+" : "") + ((mods & 1) != 0 ? "Alt+" : "") +
                    ((mods & 4) != 0 ? "Shift+" : "") + KeyInterop.KeyFromVirtualKey(vk), IsEnabled = podsState.Initialized };
                AutomationProperties.SetName(field, "Shortcut for " + action);
                field.GotKeyboardFocus += (_, _) => { field.Text = "Press shortcut…"; SetPodsRecording(true); };
                field.LostKeyboardFocus += (_, _) => SetPodsRecording(false);
                field.PreviewKeyDown += (_, args) =>
                {
                    args.Handled = true;
                    var key = args.Key == Key.System ? args.SystemKey : args.Key;
                    if (key == Key.Escape) { field.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)); return; }
                    if (key is Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return;
                    if (key == Key.Back) _ = SendPodsAsync(new { type = "setHotkey", name, value = (object?)null });
                    else
                    {
                        var modifiers = Keyboard.Modifiers;
                        var mask = (modifiers.HasFlag(ModifierKeys.Alt) ? 1 : 0) | (modifiers.HasFlag(ModifierKeys.Control) ? 2 : 0) |
                            (modifiers.HasFlag(ModifierKeys.Shift) ? 4 : 0) | (modifiers.HasFlag(ModifierKeys.Windows) ? 8 : 0);
                        _ = SendPodsAsync(new { type = "setHotkey", name, value = new { vk = KeyInterop.VirtualKeyFromKey(key), mods = mask } });
                    }
                    field.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                };
                row.Children.Add(field);
                body.Children.Add(row);
                if (S(binding, "status") is "conflict" or "taken" or "reserved") Note("Shortcut " + S(binding, "status") + ". Choose another combination.");
            }
        }

        void SetupPage()
        {
            var preferences = DockPods.Load();
            Section("Bluetooth bridge");
            Note("Advanced AirPods controls use WPods' Bluetooth bridge and signed USB/IP driver. Setup needs administrator rights and may reconnect Bluetooth devices. Turn off WPods' separate sign-in launch in Setup and keep its tray app closed. The dock handles its own startup and monitoring.");
            Note(DockPods.FindEngine(preferences) is { } engine ? "Bridge files: " + engine : "The Bluetooth bridge is not installed.");
            var path = new TextBox { Text = preferences.Engine ?? DockPods.FindEngine(preferences) ?? "", Margin = new Thickness(0, 0, 0, 8) };
            AutomationProperties.SetName(path, "Existing AirPods bridge folder");
            body.Children.Add(path);
            body.Children.Add(ActionButton("Use this folder", () =>
            {
                var chosen = path.Text.Trim();
                if (!Path.IsPathFullyQualified(chosen) || !File.Exists(Path.Combine(chosen, "wpods_native.dll")))
                { podsState.Fail("Choose the folder containing wpods_native.dll."); Render(); return; }
                DockPods.Save(DockPods.Load() with { Engine = chosen });
                Reconnect();
            }));
            var install = ActionButton("Install Bluetooth bridge");
            install.Click += (_, _) => _ = InstallAsync();
            body.Children.Add(install);
            body.Children.Add(QuietButton("Reconnect backend", Reconnect));
            body.Children.Add(QuietButton("Retry Bluetooth adapter", () => _ = SendPodsAsync(new { type = "retryBluetooth" })));
            body.Children.Add(QuietButton("Pair new AirPods", PairGuide));
            if (PodsState.Bool(podsState.Get("adapterUnsupported")) == true || PodsState.Bool(podsState.Get("unsupported")) == true)
                Note("This Bluetooth adapter is not supported by the bridge. A supported USB Bluetooth adapter is required.");
            if (PodsState.Bool(podsState.Get("restartPending")) == true || PodsState.Bool(podsState.Get("pending")) == true)
                Note("The bridge needs a Windows restart to finish installation. Save your work and restart when convenient.");
            Section("Background behavior");
            Toggle("Monitor AirPods in the background", preferences.Monitor, value =>
            {
                DockPods.Save(DockPods.Load() with { Monitor = value });
                if (value) _ = StartPodsAsync(); else ReleasePodsIfUnused();
            });
            Toggle("Show nearby connection offers", preferences.Nearby, value => DockPods.Save(DockPods.Load() with { Nearby = value }));
            Toggle("Show battery and hotkey notifications", preferences.Alerts, value => DockPods.Save(DockPods.Load() with { Alerts = value }));
            Toggle("Launch dock at Windows sign-in", DockStartup.Enabled(), DockStartup.Set);
            Note("With monitoring off, the AirPods backend exits 15 seconds after you leave the widget. Noise suppression and device capture run only when needed. Low latency and mixer playback stay optional.");
            var languages = PodsState.Array(podsState.Get("languages"));
            if (languages.Length > 0) Select("AirPods control language", new[] { new PodsChoice("", "Same as Windows") }.Concat(languages.Select(item =>
                new PodsChoice(S(item, "code")!, S(item, "originalName") ?? S(item, "engName") ?? "Language"))), PodsState.String(podsState.Get("language")) ?? "",
                code => _ = SendPodsAsync(new { type = "setLanguage", code }));
            var update = podsState.Get("update");
            if (update.ValueKind == JsonValueKind.Object)
            {
                Section("Bridge updates");
                Note("Installed bridge: " + S(update, "version") + (S(update, "available") is { } version ? " · Available: " + version : ""));
                Toggle("Check for bridge updates automatically", B(update, "auto") == true,
                    value => _ = SendPodsAsync(new { type = "setAutoUpdate", value }));
                body.Children.Add(QuietButton("Check for bridge update", () => _ = SendPodsAsync(new { type = "checkUpdate" })));
                if (S(update, "available") != null) body.Children.Add(QuietButton("Install bridge update", () => _ = SendPodsAsync(new { type = "updateNow" })));
            }
            body.Children.Add(QuietButton("Source and licenses", () => OpenTarget("https://github.com/FPNDev/wpods/tree/" + DockPods.SourceRevision)));
            return;

            async Task InstallAsync()
            {
                install.IsEnabled = false;
                status.Text = "Downloading and verifying the bridge installer…";
                try
                {
                    var installer = await PodsConnection.DownloadSetupAsync(cancellation);
                    var setup = Process.Start(new ProcessStartInfo(installer) { UseShellExecute = true, Verb = "runas" });
                    if (setup != null) { using (setup) await setup.WaitForExitAsync(cancellation); }
                    if (!cancellation.IsCancellationRequested) Reconnect();
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception or OperationCanceledException or System.Net.Http.HttpRequestException)
                { if (!cancellation.IsCancellationRequested) { podsState.Fail(error.Message); Render(); } }
            }
        }
        void Reconnect()
        {
            podsConnection?.Dispose();
            podsConnection = null;
            podsState.Clear();
            _ = StartPodsAsync();
            Render();
        }
        void PairGuide()
        {
            body.Children.Clear();
            Section("Pair your AirPods");
            Note("1. Open the case near this PC. For AirPods Max, take them out of the Smart Case.");
            Note("2. Enter pairing mode until the status light flashes white. Depending on the model, hold the setup button or double-tap the case front.");
            Note("3. Choose your AirPods in Windows Add a device, then return here and Connect.");
            body.Children.Add(ActionButton("Add a Bluetooth device", () => OpenTarget("ms-settings-connectabledevices:devicediscovery")));
        }
    }
}
