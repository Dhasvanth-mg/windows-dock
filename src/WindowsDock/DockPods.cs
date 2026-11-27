using System.IO;
using System.Text.Json;

namespace WindowsDock;

internal sealed record PodsPreferences(bool Monitor = false, bool Nearby = true, bool Alerts = true,
    string? Engine = null, string? Selected = null);

internal static class DockPods
{
    internal const string FileName = "airpods.json";
    internal const string SourceRevision = "c250800c522607b3ae3057e16110b7584b1395aa";
    internal const string InstallerUrl = "https://github.com/FPNDev/wpods/releases/download/v0.4.4/WPods-Setup.exe";
    internal const string InstallerHash = "abce60c00977c320155268553456497b1207085cad167b6aa33bb6358b4d529a";
    internal static PodsPreferences Load() => DockData.Read<PodsPreferences>(FileName) ?? new();
    internal static void Save(PodsPreferences value) => DockData.Save(FileName, value);
    internal static string? FindEngine(PodsPreferences preferences)
    {
        string?[] candidates = [preferences.Engine,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WPods"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "WPods")];
        return candidates.FirstOrDefault(path => !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path) &&
            File.Exists(Path.Combine(path, "wpods_native.dll")));
    }
}

internal sealed class PodsState
{
    private readonly Dictionary<string, JsonElement> fields = new(StringComparer.Ordinal);
    internal string? Error { get; private set; }
    internal string? Notice { get; private set; }
    internal bool Initialized { get; private set; }
    internal JsonElement Get(string name) => fields.GetValueOrDefault(name);
    internal JsonElement State => Get("state");
    internal JsonElement[] Devices => Array(Get("devices"));
    internal string? Attached => String(Get("attached"));
    internal void Clear(string? error = null) { fields.Clear(); Initialized = false; Error = error; }
    internal void Fail(string error) => Error = error;
    internal void ClearNotice() { Error = null; Notice = null; }
    internal void Apply(string channel, JsonElement message)
    {
        if (message.ValueKind != JsonValueKind.Object) throw new JsonException("Invalid AirPods message.");
        var type = String(Property(message, "type"));
        if (channel == "host" && type == "failure") { Error = String(Property(message, "text")); return; }
        if (channel == "alert") { Notice = String(Property(message, "text")); return; }
        if (channel == "popup")
        {
            if (Property(message, "offers").ValueKind == JsonValueKind.Array) fields["offers"] = message.GetProperty("offers").Clone();
            return;
        }
        if (channel != "main") return;
        if (type == "init") { fields.Clear(); Initialized = true; Error = null; }
        if (type == "devices" && Attached != String(Property(message, "attached"))) fields.Remove("state");
        if (type is "battery" or "ear" or "listeningMode" or "heartRate" or "caps" or "checking" or "settings")
        {
            var merged = State.ValueKind == JsonValueKind.Object
                ? State.EnumerateObject().ToDictionary(item => item.Name, item => item.Value.Clone(), StringComparer.Ordinal)
                : new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            var body = type == "settings" ? Property(message, "settings") : message;
            if (body.ValueKind == JsonValueKind.Object)
                foreach (var item in body.EnumerateObject().Where(item => item.Name != "type")) merged[item.Name] = item.Value.Clone();
            fields["state"] = JsonSerializer.SerializeToElement(merged);
            return;
        }
        if (type == "hostSettings")
        {
            var id = String(Property(message, "id"));
            fields["devices"] = JsonSerializer.SerializeToElement(Devices.Select(device =>
            {
                var values = device.EnumerateObject().ToDictionary(item => item.Name, item => item.Value.Clone());
                if (String(Property(device, "id")) == id) values["host"] = message.GetProperty("host").Clone();
                return values;
            }).ToArray());
            return;
        }
        if (type == "micStage")
        {
            var slot = String(Property(message, "slot"));
            if (slot is "mode" or "enhancement") fields["micStage-" + slot] = message.Clone();
            return;
        }
        if (type == "toast")
        {
            var id = String(Property(message, "toast")) ?? "requestFailed";
            var device = Devices.FirstOrDefault(item => String(Property(item, "id")) == String(Property(message, "device")));
            Notice = Label("toast." + id, id).Replace("{name}", String(Property(device, "name")) ?? "AirPods", StringComparison.Ordinal)
                .Replace("{code}", String(Property(message, "code")) ?? "", StringComparison.Ordinal);
            return;
        }
        foreach (var item in message.EnumerateObject().Where(item => item.Name != "type"))
            fields[type == "micConfig" && item.Name == "config" ? "micConfig" :
                type == "mic" && item.Name == "status" ? "mic" : item.Name] = item.Value.Clone();
    }
    internal string Label(string key, string fallback)
    {
        var value = String(Property(Get("labels"), key));
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }
    internal static JsonElement Property(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : default;
    internal static JsonElement[] Array(JsonElement element) => element.ValueKind == JsonValueKind.Array ? element.EnumerateArray().ToArray() : [];
    internal static string? String(JsonElement element) => element.ValueKind == JsonValueKind.String ? element.GetString() : null;
    internal static bool? Bool(JsonElement element) => element.ValueKind is JsonValueKind.True or JsonValueKind.False ? element.GetBoolean() : null;
    internal static int? Number(JsonElement element) => element.TryGetInt32Safe();
}

internal static class PodsJson
{
    internal static int? TryGetInt32Safe(this JsonElement element) =>
        element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var number) ? number : null;
}
