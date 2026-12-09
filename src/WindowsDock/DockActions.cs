using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Windows.Devices.Radios;

namespace WindowsDock;

internal sealed record DockAction(string Name, string Preview, Func<CancellationToken, Task<string>> Execute);

internal static class DockActions
{
    internal const string ArgumentsGuide = """
        set_volume {percent: integer 0 to 100}
        set_mute {muted: boolean}
        set_app_volume {app: exact app name from dock_status, percent: integer 0 to 100}
        set_audio_output {name: exact output name from dock_status}
        apply_audio_preset {name: exact preset name from dock_status}
        playback {command: "play", "pause", "next", or "previous"}
        add_reminder {title: string, date: "YYYY-MM-DD"}
        edit_reminder {title: exact old title, date: old "YYYY-MM-DD", new_title: string, new_date: "YYYY-MM-DD"}
        complete_reminder {title: exact title, date: "YYYY-MM-DD"}
        add_todo {title: string, date: optional "YYYY-MM-DD", today if left out}
        complete_todo {title: exact title from dock_status todos, date: optional "YYYY-MM-DD" when two share a title}
        start_timer {minutes: integer 1 to 120} starts the dock's focus timer
        stop_timer {}
        set_alarm {time: "HH:MM" 24-hour, date: optional "YYYY-MM-DD", label: optional string}
        cancel_alarm {label or time from dock_status alarms}
        open_windows_focus {} opens Windows Focus and Do Not Disturb; Windows only lets the person switch it on
        add_sticky {text: string, color: optional "butter", "peach", "mint", "sky" or "lilac", show_on_today: optional boolean}
        add_memo {text: string; the first line becomes its title}
        append_note {title: a note title from dock_status notes, text: string to add on a new line}
        show_sticky_on_today {title: a sticky title from dock_status notes}
        set_radio {radio: "wifi" or "bluetooth", enabled: boolean}
        set_startup {enabled: boolean}
        pin_widget {widget: widget ID}
        favorite_widget {widget: widget ID, enabled: boolean}
        mark_activity_read {}
        skill_save {name: lowercase-hyphenated ID, description: when to use it, instructions: complete skill text, roles: array of "research", "housekeeping", "coding", "casual", "writing"}
        skill_remove {name: exact saved skill name}
        Widget IDs: audio, audio-presets, meetings, clipboard, github, workspaces, downloads, focus, notifications, assistant, activity, jobs.
        """ + "\n" + DockCanvasAgent.Guide;

    internal static DockAction Plan(string name, JsonElement args, DockDesktopSession? desktop = null, string? persona = null)
    {
        if (args.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Dock action arguments must be an object.");
        if (name.StartsWith("screen_", StringComparison.Ordinal))
            return desktop != null && persona != null ? desktop.Plan(name, args, persona) :
                throw new ArgumentException("Enable screen access in the agent chat before requesting screen actions.");
        switch (name)
        {
            case "canvas_create":
            case "canvas_edit":
                return DockCanvasAgent.Plan(name, args);
            case "skill_save":
            case "skill_remove":
                return AssistantSkills.Plan(name, args);
            case "set_volume":
                var percent = Integer(args, "percent", 0, 100);
                return Local(name, $"Set output volume to {percent}%", () => $"Output volume is {DockAudio.SetVolume(percent)}%.");
            case "set_mute":
                var muted = Boolean(args, "muted");
                return Local(name, muted ? "Mute audio output" : "Unmute audio output", () =>
                    DockAudio.SetMute(muted) ? "Audio output is muted." : "Audio output is unmuted.");
            case "set_app_volume":
                var app = String(args, "app", 120);
                var appVolume = Integer(args, "percent", 0, 100);
                return Local(name, $"Set {app} volume to {appVolume}%", () =>
                {
                    AudioPresets.ChangeAppVolume(app, appVolume);
                    return $"Set {app} volume to {appVolume}%.";
                });
            case "set_audio_output":
                var output = String(args, "name", 256);
                return Local(name, $"Switch audio output to {output}", () => $"Default audio output is {DockAudio.SetOutput(output)}.");
            case "apply_audio_preset":
                var preset = String(args, "name", 40);
                return Local(name, $"Apply audio preset {preset}", () => AudioPresets.Apply(Presets().FirstOrDefault(
                    item => item.Name.Equals(preset, StringComparison.OrdinalIgnoreCase)) ??
                    throw new InvalidOperationException("That audio preset could not be found.")));
            case "playback":
                var media = String(args, "command", 8);
                if (media is not ("play" or "pause" or "next" or "previous"))
                    throw new ArgumentException("Choose play, pause, next, or previous.");
                return new(name, $"{char.ToUpperInvariant(media[0])}{media[1..]} in the current media session", token => DockAudio.PlaybackAsync(media, token));
            case "add_reminder":
                var added = ReadReminder(args, "title", "date");
                return Local(name, $"Add reminder “{added.Title}” for {added.Date:d}", () =>
                {
                    DockReminders.Add(added);
                    return $"“{added.Title}” is in Reminders for {added.Date:d}.";
                });
            case "edit_reminder":
                var before = ReadReminder(args, "title", "date");
                var after = ReadReminder(args, "new_title", "new_date");
                return Local(name, $"Change “{before.Title}” ({before.Date:d}) to “{after.Title}” ({after.Date:d})", () =>
                {
                    DockReminders.Change(before, after);
                    return $"Reminder updated to “{after.Title}” for {after.Date:d}.";
                });
            case "complete_reminder":
                var done = ReadReminder(args, "title", "date");
                return Local(name, $"Complete reminder “{done.Title}” ({done.Date:d})", () =>
                {
                    DockReminders.Change(done, null);
                    return $"Completed “{done.Title}”.";
                });
            case "start_timer":
                var minutes = Integer(args, "minutes", 1, 120);
                return Local(name, $"Start a {minutes}-minute focus timer", () =>
                {
                    DockData.Update<FocusState>("focus.json", _ => new(minutes, DateTimeOffset.Now.AddMinutes(minutes)));
                    return $"Started a {minutes}-minute focus timer.";
                });
            case "stop_timer":
                return Local(name, "Stop the focus timer", () =>
                {
                    DockData.Update<FocusState>("focus.json", state => new(state?.Minutes ?? 25, null));
                    return "Focus timer stopped.";
                });
            case "add_todo":
                var todoTitle = String(args, "title", 160);
                var todoDate = OptionalDate(args, "date") ?? DateTime.Today;
                return Local(name, $"Add to-do “{todoTitle}” for {DayName(todoDate)}", () =>
                {
                    DockReminders.Add(new(todoTitle, todoDate));
                    return $"Added “{todoTitle}” to your to-dos for {DayName(todoDate)}.";
                });
            case "complete_todo":
                var finished = FindTodo(String(args, "title", 160), OptionalDate(args, "date"));
                return Local(name, $"Mark “{finished.Title}” ({DayName(finished.Date)}) done", () =>
                {
                    DockReminders.Change(finished, null);
                    return $"Marked “{finished.Title}” done.";
                });
            case "set_alarm":
                var alarmAt = DockAlarms.When(String(args, "time", 5), Optional(args, "date", 10), DateTimeOffset.Now);
                var alarmLabel = Optional(args, "label", DockAlarms.LabelLimit) ?? "Alarm";
                if (alarmAt <= DateTimeOffset.Now)
                    throw new ArgumentException("That time has already passed.");
                return Local(name, $"Set an alarm “{alarmLabel}” for {Moment(alarmAt)}", () =>
                {
                    DockAlarms.Add(alarmLabel, alarmAt, DateTimeOffset.Now);
                    return $"Alarm set for {Moment(alarmAt)}.";
                });
            case "cancel_alarm":
                var target = FindAlarm(Optional(args, "label", DockAlarms.LabelLimit), Optional(args, "time", 5));
                return Local(name, $"Cancel the alarm “{target.Label}” at {Moment(target.At)}", () =>
                    DockAlarms.Remove(target.Id) ? $"Cancelled the alarm for {Moment(target.At)}." : "That alarm had already rung or been removed.");
            case "open_windows_focus":
                return Local(name, "Open Windows Focus and Do Not Disturb", () =>
                {
                    ShellIntegration.Launch("ms-settings:quiethours");
                    return "Opened Windows Focus. Windows asks you to switch Do Not Disturb on there yourself.";
                });
            case "add_sticky":
                var stickyText = Text(args, "text", 2000);
                var paper = Optional(args, "color", 16)?.ToLowerInvariant();
                if (paper != null && DockNotes.Papers.All(item => item.Id != paper))
                    throw new ArgumentException("Choose butter, peach, mint, sky or lilac for the sticky.");
                var onToday = args.TryGetProperty("show_on_today", out _) && Boolean(args, "show_on_today");
                return Local(name, $"Add a sticky: “{Short(stickyText)}”" + (onToday ? " and show it on Today" : ""), () =>
                {
                    var sticky = DockNotes.Add(DockNotes.Sticky, stickyText, paper);
                    if (onToday)
                        DockNotes.Change(sticky.Id, note => note with { Pinned = true });
                    return onToday ? "Added the sticky and put it on Today." : "Added the sticky to Notes.";
                });
            case "add_memo":
                var memoText = Text(args, "text", DockNotes.TextLimit);
                return Local(name, $"Add a memo: “{Short(memoText)}”", () =>
                {
                    DockNotes.Add(DockNotes.Memo, memoText);
                    return $"Added the memo “{DockNotes.Title(new(Guid.Empty, DockNotes.Memo, memoText, "", false, DateTimeOffset.Now))}”.";
                });
            case "append_note":
                var appended = FindNote(String(args, "title", 80), null);
                var addition = Text(args, "text", 2000);
                return Local(name, $"Add “{Short(addition)}” to the {(appended.Kind == DockNotes.Sticky ? "sticky" : "memo")} “{DockNotes.Title(appended)}”", () =>
                {
                    DockNotes.Change(appended.Id, note => note with
                    {
                        Text = note.Text.TrimEnd() + (note.Text.Trim().Length == 0 ? "" : "\n") + addition, Updated = DateTimeOffset.UtcNow
                    });
                    return $"Added to “{DockNotes.Title(appended)}”.";
                });
            case "show_sticky_on_today":
                var shown = FindNote(String(args, "title", 80), DockNotes.Sticky);
                return Local(name, $"Show the sticky “{DockNotes.Title(shown)}” on Today", () =>
                {
                    DockNotes.Change(shown.Id, note => note with { Pinned = true });
                    return $"“{DockNotes.Title(shown)}” is now the sticky on Today.";
                });
            case "set_radio":
                var kind = DockRadios.Kind(String(args, "radio", 16));
                var radioEnabled = Boolean(args, "enabled");
                return new(name, $"Turn {(radioEnabled ? "on" : "off")} {DockRadios.Label(kind)}",
                    token => DockRadios.SetAsync(kind, radioEnabled, token));
            case "set_startup":
                var startup = Boolean(args, "enabled");
                return Local(name, startup ? "Start Windows Dock at Windows sign-in" : "Remove Windows Dock from sign-in startup", () =>
                {
                    DockStartup.Set(startup);
                    return startup ? "Windows Dock is registered to start at sign-in." : "Windows Dock was removed from sign-in startup.";
                });
            case "pin_widget":
                var pin = DockWidgetLayout.WidgetId(String(args, "widget", 32));
                return Local(name, $"Pin {pin} above favorites", () =>
                {
                    DockWidgetLayout.Pin(pin);
                    return $"Pinned {pin} at the top of Widgets.";
                });
            case "favorite_widget":
                var favorite = DockWidgetLayout.WidgetId(String(args, "widget", 32));
                var enabled = Boolean(args, "enabled");
                return Local(name, enabled ? $"Add {favorite} to favorites" : $"Remove {favorite} from favorites", () =>
                {
                    var layout = DockWidgetLayout.SetFavorite(favorite, enabled);
                    if (enabled && !layout.Favorites.Contains(favorite))
                        throw new InvalidOperationException(layout.Pinned == favorite
                            ? "That widget is already pinned." : "All four favorite slots are filled. Remove one first.");
                    return enabled ? $"Added {favorite} to favorites." : $"Removed {favorite} from favorites.";
                });
            case "mark_activity_read":
                return Local(name, "Mark the activity inbox read", () =>
                {
                    var last = DockData.Read<InboxItem[]>("activity-inbox.json")?.FirstOrDefault();
                    if (last == null)
                        return "The activity inbox is empty.";
                    DockData.Update<DateTimeOffset>("activity-seen.json", seen => last.At > seen ? last.At : seen);
                    return "Marked the activity inbox read.";
                });
            default:
                throw new ArgumentException("That tool is unavailable in Windows Dock.");
        }
    }

    internal static async Task<string> StatusAsync(CancellationToken token)
    {
        var layout = DockWidgetLayout.Load();
        var timer = DockData.Read<FocusState>("focus.json");
        (int Percent, bool Muted)? output = null;
        string[] outputs = [];
        string[] apps = [];
        try { output = DockAudio.Output(); outputs = DockAudio.Outputs(); apps = AudioPresets.ActiveApps(); }
        catch (Exception error) when (error is COMException or InvalidOperationException) { }
        return JsonSerializer.Serialize(new
        {
            volume = output?.Percent,
            muted = output?.Muted,
            outputs,
            apps,
            audioPresets = Presets().Select(item => item.Name),
            wifi = await ReadRadioAsync(RadioKind.WiFi, token),
            bluetooth = await ReadRadioAsync(RadioKind.Bluetooth, token),
            startup = DockStartup.Enabled(),
            focusEnds = timer?.Ends > DateTimeOffset.Now ? timer.Ends : null,
            layout,
            todos = Todos().Select(item => new { item.Title, date = item.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) }),
            alarms = DockAlarms.Load().Select(alarm => new { alarm.Label, at = alarm.At.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) }),
            notes = NoteSummaries()
        });
    }

    // What an assistant may see of your notes: the title and kind of each, plus which sticky is on Today. Notes that
    // look like they hold a password, key or card number are withheld entirely, title included.
    internal static object[] NoteSummaries() => DockNotes.Load()
        .Where(note => !AssistantLearning.LooksSecret(note.Text))
        .OrderByDescending(note => note.Updated).Take(40)
        .Select(note => (object)new { title = DockNotes.Title(note), kind = note.Kind, onToday = note.Pinned && note.Kind == DockNotes.Sticky })
        .ToArray();

    private static IEnumerable<Reminder> Todos() =>
        DockReminders.Load().Where(item => item.Date <= DateTime.Today.AddDays(30)).OrderBy(item => item.Date).Take(60);

    private static Reminder FindTodo(string title, DateTime? date)
    {
        var matches = DockReminders.Load().Where(item => item.Title.Equals(title, StringComparison.OrdinalIgnoreCase) &&
            (date == null || item.Date == date)).ToArray();
        return matches.Length switch
        {
            1 => matches[0],
            0 => throw new ArgumentException($"There is no to-do called “{title}”. Check dock_status for the exact title."),
            _ => throw new ArgumentException($"More than one to-do is called “{title}”. Add its date.")
        };
    }

    private static DockAlarm FindAlarm(string? label, string? time)
    {
        if (label == null && time == null)
            throw new ArgumentException("Give the alarm's label or time.");
        var matches = DockAlarms.Load().Where(alarm =>
            (label == null || alarm.Label.Equals(label, StringComparison.OrdinalIgnoreCase)) &&
            (time == null || alarm.At.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture) == time.Trim().PadLeft(5, '0'))).ToArray();
        return matches.Length switch
        {
            1 => matches[0],
            0 => throw new ArgumentException("No alarm matches that. Check dock_status for the alarms that are set."),
            _ => throw new ArgumentException("More than one alarm matches. Give both the label and the time.")
        };
    }

    // A note is named by its title, the first line. An exact title wins; otherwise one note whose title starts with
    // what was given. Notes withheld from assistants cannot be found or changed by them either.
    private static DockNote FindNote(string title, string? kind)
    {
        var notes = DockNotes.Load().Where(note => (kind == null || note.Kind == kind) && !AssistantLearning.LooksSecret(note.Text)).ToArray();
        var exact = notes.Where(note => DockNotes.Title(note).Equals(title, StringComparison.OrdinalIgnoreCase)).ToArray();
        var matches = exact.Length > 0 ? exact
            : notes.Where(note => DockNotes.Title(note).StartsWith(title, StringComparison.OrdinalIgnoreCase)).ToArray();
        var noun = kind == DockNotes.Sticky ? "sticky" : "note";
        return matches.Length switch
        {
            1 => matches[0],
            0 => throw new ArgumentException($"There is no {noun} called “{title}”. Check dock_status for note titles."),
            _ => throw new ArgumentException($"More than one {noun} matches “{title}”. Use the full title.")
        };
    }

    private static string? Optional(JsonElement args, string key, int limit) =>
        args.TryGetProperty(key, out var value) && value.ValueKind != JsonValueKind.Null ? String(args, key, limit) : null;

    private static DateTime? OptionalDate(JsonElement args, string key)
    {
        if (Optional(args, key, 10) is not { } value)
            return null;
        return DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date.Date : throw new ArgumentException($"Enter {key} as YYYY-MM-DD.");
    }

    private static string DayName(DateTime date) =>
        date == DateTime.Today ? "today" : date == DateTime.Today.AddDays(1) ? "tomorrow" : date.ToString("ddd, MMM d", CultureInfo.CurrentCulture);

    private static string Moment(DateTimeOffset at)
    {
        var local = at.ToLocalTime();
        var day = local.Date == DateTime.Today ? "today" : local.Date == DateTime.Today.AddDays(1) ? "tomorrow" : local.ToString("ddd, MMM d", CultureInfo.CurrentCulture);
        return $"{local.ToString("t", CultureInfo.CurrentCulture)} {day}";
    }

    private static string Short(string text)
    {
        var line = text.Replace('\n', ' ').Trim();
        return line.Length > 60 ? line[..60].TrimEnd() + "…" : line;
    }

    internal static string String(JsonElement args, string key, int limit) =>
        args.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String &&
        value.GetString()?.Trim() is { Length: > 0 } text && text.Length <= limit && !text.Any(char.IsControl)
            ? text : throw new ArgumentException($"Enter a value for {key} of up to {limit} characters.");

    // Note text may run over several lines, so line breaks and tabs are allowed; other control characters are not.
    internal static string Text(JsonElement args, string key, int limit) =>
        args.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String &&
        value.GetString()?.Replace("\r\n", "\n").Trim() is { Length: > 0 } text && text.Length <= limit &&
        !text.Any(character => char.IsControl(character) && character is not ('\n' or '\t'))
            ? text : throw new ArgumentException($"Enter {key} of up to {limit} characters.");

    internal static bool IsActionError(Exception error) =>
        error is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException or
        COMException or System.Security.SecurityException or System.ComponentModel.Win32Exception or
        System.Net.Http.HttpRequestException or ModelContextProtocol.McpException or JsonException;

    private static async Task<string> ReadRadioAsync(RadioKind kind, CancellationToken token)
    {
        try { return await DockRadios.StateAsync(kind, token); }
        catch (Exception error) when (IsActionError(error)) { return "unavailable"; }
    }

    private static Reminder ReadReminder(JsonElement args, string titleKey, string dateKey)
    {
        var title = String(args, titleKey, 160);
        var value = String(args, dateKey, 10);
        if (!DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw new ArgumentException($"Enter {dateKey} as YYYY-MM-DD.");
        return new(title, date.Date);
    }

    private static bool Boolean(JsonElement args, string key) =>
        args.TryGetProperty(key, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean() : throw new ArgumentException($"Set {key} to true or false.");

    internal static int Integer(JsonElement args, string key, int minimum, int maximum) =>
        args.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetInt32(out var number) && number >= minimum && number <= maximum
            ? number : throw new ArgumentException($"Set {key} to a whole number from {minimum} to {maximum}.");

    private static IEnumerable<AudioPreset> Presets() => (DockData.Read<AudioPreset[]>("audio-presets.json") ?? [])
        .Where(item => item is { Name.Length: > 0, DeviceId.Length: > 0, Apps: not null });

    private static DockAction Local(string name, string preview, Func<string> apply) => new(name, preview, token =>
    {
        token.ThrowIfCancellationRequested();
        return Task.FromResult(apply());
    });
}
