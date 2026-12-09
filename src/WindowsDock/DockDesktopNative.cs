using System.Diagnostics;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Automation;

namespace WindowsDock;

internal static class DockDesktopNative
{
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct NativePoint { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct Input { public uint Type; public InputUnion Data; }
    [StructLayout(LayoutKind.Explicit)] private struct InputUnion
    { [FieldOffset(0)] public MouseInput Mouse; [FieldOffset(0)] public KeyInput Key; }
    [StructLayout(LayoutKind.Sequential)] private struct MouseInput { public int X, Y; public uint Data, Flags, Time; public nuint Extra; }
    [StructLayout(LayoutKind.Sequential)] private struct KeyInput { public ushort Virtual, Scan; public uint Flags, Time; public nuint Extra; }
    private delegate bool WindowVisitor(nint handle, nint data);

    internal static DesktopTarget[] Windows()
    {
        var result = new List<DesktopTarget>();
        EnumWindows((handle, _) =>
        {
            try { if (Target(handle) is { } target) result.Add(target); }
            catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception) { }
            return true;
        }, 0);
        return result.OrderBy(window => window.Title, StringComparer.CurrentCultureIgnoreCase).Take(80).ToArray();
    }

    private static DesktopTarget? Target(nint handle)
    {
        if (!IsWindowVisible(handle) || IsIconic(handle) || !GetWindowRect(handle, out var bounds) ||
            bounds.Right - bounds.Left < 160 || bounds.Bottom - bounds.Top < 80) return null;
        GetWindowThreadProcessId(handle, out var pid);
        if (pid == 0 || pid == Environment.ProcessId) return null;
        if (DwmGetWindowAttribute(handle, 14, out var cloaked, 4) == 0 && cloaked != 0) return null;
        var title = new StringBuilder(512); GetWindowText(handle, title, title.Capacity);
        if (title.Length == 0 || title.ToString() == "Program Manager") return null;
        using var process = Process.GetProcessById((int)pid);
        return new(handle.ToInt64(), pid, title.ToString(), process.ProcessName,
            new Rect(bounds.Left, bounds.Top, bounds.Right - bounds.Left, bounds.Bottom - bounds.Top));
    }

    internal static bool Validate(DesktopTarget target)
    {
        try { return Target((nint)target.Handle) is { } current && current.ProcessId == target.ProcessId &&
            current.Title == target.Title && current.Bounds == target.Bounds; }
        catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception) { return false; }
    }

    internal static bool WithinScope(DesktopTarget root, DesktopTarget current)
    {
        if (root.ProcessId != current.ProcessId) return false;
        GetWindowThreadProcessId((nint)root.Handle, out var process);
        if (process != root.ProcessId) return false;
        var handle = (nint)current.Handle;
        for (var depth = 0; handle != 0 && depth < 32; depth++, handle = GetWindow(handle, 4))
        {
            GetWindowThreadProcessId(handle, out process);
            if (process != root.ProcessId) return false;
            if (handle == (nint)root.Handle) return true;
        }
        return false;
    }

    internal static DesktopObservation Observe(DesktopTarget target, bool image, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var currentTarget = Target((nint)target.Handle);
        if (currentTarget == null || currentTarget.ProcessId != target.ProcessId) throw new InvalidOperationException("The shared app closed. Select an app again.");
        var popup = Target(GetForegroundWindow());
        if (popup == null || !WithinScope(target, popup)) popup = Target(GetLastActivePopup((nint)target.Handle));
        if (popup != null && WithinScope(target, popup)) currentTarget = popup;
        target = currentTarget;
        if (target.Bounds.Width * target.Bounds.Height > 16_000_000) throw new InvalidOperationException("Resize the shared window before reading it.");
        var ratio = Math.Min(1, Math.Min(1440 / target.Bounds.Width, 1000 / target.Bounds.Height));
        var width = Math.Max(1, (int)Math.Round(target.Bounds.Width * ratio));
        var height = Math.Max(1, (int)Math.Round(target.Bounds.Height * ratio));
        var controls = Controls(target, width, height, token).Select(entry => entry.Control).ToArray();
        ChatMedia? picture = null;
        if (image)
        {
            token.ThrowIfCancellationRequested();
            using var full = new System.Drawing.Bitmap((int)target.Bounds.Width, (int)target.Bounds.Height);
            using (var graphics = System.Drawing.Graphics.FromImage(full))
            {
                var dc = graphics.GetHdc();
                bool copied;
                try { copied = PrintWindow((nint)target.Handle, dc, 2); }
                finally { graphics.ReleaseHdc(dc); }
                if (copied)
                {
                    using var scaled = new System.Drawing.Bitmap(full, width, height);
                    using var stream = new MemoryStream(); scaled.Save(stream, ImageFormat.Png);
                    picture = new("shared-window.png", "image/png", stream.ToArray());
                }
            }
        }
        token.ThrowIfCancellationRequested();
        return new(Guid.NewGuid(), target, controls, picture, width, height, DateTimeOffset.UtcNow);
    }

    private static (DesktopControl Control, AutomationElement Element)[] Controls(DesktopTarget target, int width, int height, CancellationToken token)
    {
        var result = new List<(DesktopControl, AutomationElement)>();
        try
        {
            var root = AutomationElement.FromHandle((nint)target.Handle);
            var walker = TreeWalker.ControlViewWalker;
            var stack = new Stack<AutomationElement>(); stack.Push(root);
            var visited = 0;
            var remaining = 16_000;
            while (stack.Count > 0 && visited++ < 240 && result.Count < 100 && remaining > 0)
            {
                token.ThrowIfCancellationRequested();
                var element = stack.Pop();
                var state = element.Current;
                if (state.IsPassword) continue;
                if (!state.IsOffscreen && state.IsEnabled && state.BoundingRectangle.Width > 0 && state.BoundingRectangle.Height > 0)
                {
                    var rectangle = state.BoundingRectangle;
                    rectangle.Intersect(target.Bounds);
                    if (!rectangle.IsEmpty)
                    {
                        var name = DockDeskspaces.Clip(state.Name ?? "", 160);
                        string? value = null;
                        var set = element.TryGetCurrentPattern(ValuePattern.Pattern, out var editable) && !((ValuePattern)editable).Current.IsReadOnly;
                        if (editable is ValuePattern text) value = DockDeskspaces.Clip(text.Current.Value ?? "", 400);
                        remaining -= name.Length + (value?.Length ?? 0);
                        var local = new Rect((rectangle.X - target.Bounds.X) * width / target.Bounds.Width,
                            (rectangle.Y - target.Bounds.Y) * height / target.Bounds.Height,
                            rectangle.Width * width / target.Bounds.Width, rectangle.Height * height / target.Bounds.Height);
                        var toggles = element.TryGetCurrentPattern(TogglePattern.Pattern, out var toggle);
                        result.Add((new("e" + result.Count, name, state.ControlType.ProgrammaticName, local,
                            element.TryGetCurrentPattern(InvokePattern.Pattern, out _), set,
                            toggles, value, string.Join(",", element.GetRuntimeId()), toggles ? ((TogglePattern)toggle).Current.ToggleState.ToString() : null, state.HasKeyboardFocus), element));
                    }
                }
                var children = new List<AutomationElement>();
                for (var child = walker.GetFirstChild(element); child != null && children.Count < 100; child = walker.GetNextSibling(child)) children.Add(child);
                for (var index = children.Count - 1; index >= 0; index--) stack.Push(children[index]);
            }
        }
        catch (Exception error) when (error is ElementNotAvailableException or ElementNotEnabledException or COMException or UnauthorizedAccessException) { }
        return result.ToArray();
    }

    internal static string Perform(DesktopObservation observation, string action, JsonElement args, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!Validate(observation.Target)) throw new InvalidOperationException("The shared app changed. Read it again.");
        if (action is "screen_invoke" or "screen_set_text" or "screen_toggle")
        {
            var saved = observation.Controls.First(control => control.Id == DockActions.String(args, "element", 20));
            var current = Controls(observation.Target, observation.ImageWidth, observation.ImageHeight, token)
                .FirstOrDefault(entry => entry.Control.Runtime == saved.Runtime && entry.Control.Name == saved.Name && entry.Control.Kind == saved.Kind);
            if (current.Element == null) throw new InvalidOperationException("That control changed. Read the app again.");
            token.ThrowIfCancellationRequested();
            if (action == "screen_invoke" && current.Element.TryGetCurrentPattern(InvokePattern.Pattern, out var invoke)) ((InvokePattern)invoke).Invoke();
            else if (action == "screen_set_text" && current.Element.TryGetCurrentPattern(ValuePattern.Pattern, out var value) && !((ValuePattern)value).Current.IsReadOnly)
                ((ValuePattern)value).SetValue(DockDesktopSession.InputText(args));
            else if (action == "screen_toggle" && current.Element.TryGetCurrentPattern(TogglePattern.Pattern, out var toggle)) ((TogglePattern)toggle).Toggle();
            else throw new InvalidOperationException("That app control no longer supports this action.");
            return "The selected app accepted the control action. Read it again to verify the result.";
        }
        if (!SetForegroundWindow((nint)observation.Target.Handle) && GetForegroundWindow() != (nint)observation.Target.Handle)
            throw new InvalidOperationException("Bring the selected app forward and try again.");
        if (token.WaitHandle.WaitOne(120)) token.ThrowIfCancellationRequested();
        token.ThrowIfCancellationRequested();
        CheckForeground(observation.Target);
        if (new[] { 1, 2, 4, 16, 17, 18, 91, 92 }.Any(key => (GetAsyncKeyState(key) & 0x8000) != 0))
            throw new InvalidOperationException("Release the mouse buttons and modifier keys before applying screen input.");
        switch (action)
        {
            case "screen_click": case "screen_scroll":
                var x = args.GetProperty("x").GetInt32(); var y = args.GetProperty("y").GetInt32();
                var move = Move(observation, x, y);
                token.ThrowIfCancellationRequested();
                if (action == "screen_scroll") Send([move, MouseInputEvent(0x800, unchecked((uint)(args.GetProperty("steps").GetInt32() * 120)))]);
                else
                {
                    var button = args.TryGetProperty("button", out var named) ? named.GetString() : "left";
                    var down = button == "right" ? 0x8u : 0x2u; var up = button == "right" ? 0x10u : 0x4u;
                    Send([move, MouseInputEvent(down), MouseInputEvent(up)]);
                    if (button == "double") { token.ThrowIfCancellationRequested(); Mouse(down); Mouse(up); }
                }
                break;
            case "screen_drag":
                var fromX = args.GetProperty("from_x").GetInt32(); var fromY = args.GetProperty("from_y").GetInt32();
                var toX = args.GetProperty("to_x").GetInt32(); var toY = args.GetProperty("to_y").GetInt32();
                var start = Move(observation, fromX, fromY); _ = Move(observation, toX, toY);
                try
                {
                    Send([start, MouseInputEvent(2)]);
                    for (var step = 1; step <= 12; step++)
                    {
                        token.ThrowIfCancellationRequested(); CheckForeground(observation.Target);
                        Send([Move(observation, fromX + (toX - fromX) * step / 12, fromY + (toY - fromY) * step / 12)]);
                        if (token.WaitHandle.WaitOne(8)) token.ThrowIfCancellationRequested();
                    }
                }
                finally { Mouse(4); }
                break;
            case "screen_type":
                if (AutomationElement.FocusedElement?.Current.IsPassword == true) throw new InvalidOperationException("Enter passwords yourself.");
                foreach (var chunk in DockDesktopSession.InputText(args).Chunk(16))
                {
                    token.ThrowIfCancellationRequested(); CheckForeground(observation.Target);
                    if (AutomationElement.FocusedElement?.Current.IsPassword == true) throw new InvalidOperationException("Enter passwords yourself.");
                    Send(chunk.SelectMany(character => character == '\n' ? new[] { Key(13, false), Key(13, true) } :
                        new[] { Unicode(character, false), Unicode(character, true) }).ToArray());
                    if (token.WaitHandle.WaitOne(10)) token.ThrowIfCancellationRequested();
                }
                break;
            case "screen_keys":
                var keys = Keys(DockActions.String(args, "keys", 60));
                try { foreach (var key in keys) { token.ThrowIfCancellationRequested(); CheckForeground(observation.Target); Send([Key(key, false)]); } }
                finally { foreach (var key in keys.Reverse()) Send([Key(key, true)]); }
                break;
            default: throw new ArgumentException("That screen action is unavailable.");
        }
        return "Sent the reviewed input to the selected app. Read the window again to verify the result.";
    }

    internal static ushort[] Keys(string text)
    {
        var names = text.ToUpperInvariant().Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (names.Length is < 1 or > 4 || names.Distinct().Count() != names.Length ||
            names.Contains("ALT") && names.Contains("TAB") || names.Contains("CTRL") && names.Contains("ESC") ||
            names.Contains("ALT") && names.Contains("ESC") || names.Contains("CTRL") && names.Contains("SHIFT") && names.Contains("ESC") ||
            names.Contains("CTRL") && names.Contains("ALT") && names.Contains("DELETE")) throw new ArgumentException("Use a shortcut within the selected app.");
        return names.Select<string, ushort>(name => name switch
        {
            "CTRL" => (ushort)17, "SHIFT" => 16, "ALT" => 18, "ENTER" => 13, "TAB" => 9, "ESC" => 27,
            "BACKSPACE" => 8, "DELETE" => 46, "LEFT" => 37, "UP" => 38, "RIGHT" => 39, "DOWN" => 40,
            "HOME" => 36, "END" => 35, "PAGEUP" => 33, "PAGEDOWN" => 34, "SPACE" => 32,
            _ when name.Length == 1 && char.IsAsciiLetterOrDigit(name[0]) => name[0],
            _ when name.StartsWith('F') && int.TryParse(name[1..], out var number) && number is >= 1 and <= 12 => (ushort)(111 + number),
            _ => throw new ArgumentException("That key is unavailable. Use app keys such as CTRL+A, TAB or ENTER.")
        }).ToArray();
    }
    private static void CheckForeground(DesktopTarget target)
    { if (GetForegroundWindow() != (nint)target.Handle) throw new InvalidOperationException("Input stopped because another app took focus."); }
    private static Input Key(ushort key, bool up) => new() { Type = 1, Data = new() { Key = new() { Virtual = key, Flags = up ? 2u : 0 } } };
    private static Input Unicode(char key, bool up) => new() { Type = 1, Data = new() { Key = new() { Scan = key, Flags = up ? 6u : 4u } } };
    private static Input MouseInputEvent(uint flags, uint data = 0) => new() { Type = 0, Data = new() { Mouse = new() { Flags = flags, Data = data } } };
    private static void Mouse(uint flags, uint data = 0) => Send([MouseInputEvent(flags, data)]);
    private static Input Move(DesktopObservation observation, int x, int y)
    {
        var screenX = observation.Target.Bounds.X + (x + .5) * observation.Target.Bounds.Width / observation.ImageWidth;
        var screenY = observation.Target.Bounds.Y + (y + .5) * observation.Target.Bounds.Height / observation.ImageHeight;
        var point = new NativePoint { X = (int)Math.Round(screenX), Y = (int)Math.Round(screenY) };
        var hit = WindowFromPoint(point);
        if (GetAncestor(hit, 2) != (nint)observation.Target.Handle)
            throw new InvalidOperationException("That point is covered by another window. Uncover the shared app and read it again.");
        var left = GetSystemMetrics(76); var top = GetSystemMetrics(77);
        return new() { Type = 0, Data = new() { Mouse = new()
        { X = (int)Math.Round((screenX - left) * 65535 / Math.Max(1, GetSystemMetrics(78) - 1)),
            Y = (int)Math.Round((screenY - top) * 65535 / Math.Max(1, GetSystemMetrics(79) - 1)), Flags = 0x8001 | 0x4000 } } };
    }
    private static void Send(Input[] inputs)
    { if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) != inputs.Length) throw new InvalidOperationException("Windows did not accept this input. The target may require different privileges."); }
    [DllImport("user32")] private static extern bool EnumWindows(WindowVisitor callback, nint data);
    [DllImport("user32")] private static extern bool GetWindowRect(nint window, out NativeRect bounds);
    [DllImport("user32")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32")] private static extern bool IsIconic(nint window);
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(nint window, out uint pid);
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern int GetWindowText(nint window, StringBuilder text, int capacity);
    [DllImport("dwmapi")] private static extern int DwmGetWindowAttribute(nint window, int attribute, out int value, int size);
    [DllImport("user32")] private static extern bool PrintWindow(nint window, nint dc, uint flags);
    [DllImport("user32")] private static extern bool SetForegroundWindow(nint window);
    [DllImport("user32")] private static extern nint GetForegroundWindow();
    [DllImport("user32")] private static extern nint GetWindow(nint window, uint relationship);
    [DllImport("user32")] private static extern nint GetLastActivePopup(nint window);
    [DllImport("user32")] private static extern int GetSystemMetrics(int index);
    [DllImport("user32")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] private static extern nint WindowFromPoint(NativePoint point);
    [DllImport("user32")] private static extern nint GetAncestor(nint window, uint flags);
    [DllImport("user32", SetLastError = true)] private static extern uint SendInput(uint count, Input[] inputs, int size);
}
