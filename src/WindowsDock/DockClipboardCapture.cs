using System.Buffers.Binary;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WindowsDock;

internal static class DockClipboardCapture
{
    internal const string OwnMarker = "WindowsDock.ClipboardEntry.v1";
    internal static Task<ClipboardEntry?> CaptureAsync(bool pin = false, bool shelf = false) => OnSta(() =>
    {
        var capture = ReadCurrent(true);
        return capture == null ? null : DockClipboardStore.Save(capture, shelf, pin);
    });

    internal static ClipboardCapture? ReadCurrent() => ReadCurrent(false);
    internal static ClipboardCapture? ReadCurrent(bool includeOwn)
    {
        if (!OpenClipboard(0)) throw new ExternalException("The clipboard is busy. Try again.");
        var formats = new List<ClipboardFormatData>();
        var paths = new List<string>();
        var used = 0L;
        try
        {
            var available = new List<(uint Id, string Name)>();
            for (uint format = EnumClipboardFormats(0); format != 0 && available.Count < 64; format = EnumClipboardFormats(format))
                available.Add((format, FormatName(format)));
            if (available.Any(item => !includeOwn && item.Name == OwnMarker || item.Name == "ExcludeClipboardContentFromMonitorProcessing")) return null;
            foreach (var item in available.Where(item => item.Name == "CanIncludeInClipboardHistory"))
                if (ReadGlobal(GetClipboardData(item.Id), 8) is { Length: > 0 } allowed && allowed.All(value => value == 0)) return null;
            foreach (var item in available)
            {
                if (item.Name is "CanIncludeInClipboardHistory" or "CanUploadToCloudClipboard" || item.Name == OwnMarker) continue;
                if (item.Id is 2 or 3 or 9 or 14)
                { formats.Add(new(item.Name, null, "Native graphics handle. Its portable image representation is retained when available.")); continue; }
                var handle = GetClipboardData(item.Id);
                if (item.Id == 15 && handle != 0)
                {
                    var count = Math.Min(DragQueryFileW(handle, uint.MaxValue, null, 0), 16);
                    for (uint index = 0; index < count; index++)
                    {
                        var path = new StringBuilder(32768);
                        if (DragQueryFileW(handle, index, path, (uint)path.Capacity) > 0) paths.Add(path.ToString());
                    }
                }
                var bytes = ReadGlobal(handle, DockClipboardStore.MaxItemBytes - used);
                formats.Add(new(item.Name, bytes, bytes == null ? "The source exposes a handle, a deferred object, or more than the remaining 32 MB limit." : null));
                used += bytes?.LongLength ?? 0;
            }
        }
        finally { CloseClipboard(); }
        var text = Text(formats.FirstOrDefault(item => item.Name == "UnicodeText")) ?? Text(formats.FirstOrDefault(item => item.Name == "Text")) ?? "";
        var files = new List<ClipboardFileData>();
        foreach (var path in paths)
        {
            try
            {
                using var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                if (source.Length is < 1 || source.Length > DockClipboardStore.MaxItemBytes - used) continue;
                var bytes = new byte[(int)source.Length]; source.ReadExactly(bytes); used += bytes.Length;
                files.Add(new(Path.GetFileName(path), bytes, DockClipboardStore.MediaType(path)));
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException) { }
        }
        var png = formats.FirstOrDefault(item => item.Bytes != null && item.Name.Equals("PNG", StringComparison.OrdinalIgnoreCase));
        if (files.Count == 0 && png?.Bytes is { } pngBytes)
            files.Add(new("Clipboard image.png", pngBytes, "image/png"));
        if (files.Count == 0)
        {
            var dib = formats.FirstOrDefault(item => item.Bytes != null && item.Name is "DibV5" or "Dib");
            if (dib?.Bytes is { } dibBytes)
            {
                try
                {
                    var image = PngFromDib(dibBytes);
                    if (image.Length <= DockClipboardStore.MaxItemBytes - used) { files.Add(new("Clipboard image.png", image, "image/png")); used += image.Length; }
                }
                catch (Exception error) when (error is ArgumentException or IOException or NotSupportedException or OverflowException) { }
            }
        }
        foreach (var pdf in formats.Where(item => item.Name.Contains("pdf", StringComparison.OrdinalIgnoreCase) && item.Bytes is { Length: >= 5 }))
            if (pdf.Bytes!.AsSpan(0, 5).SequenceEqual("%PDF-"u8)) { files.Add(new("Clipboard document.pdf", pdf.Bytes!, "application/pdf")); break; }
        if (used == 0 && formats.All(item => item.Bytes == null)) return null;
        var kind = paths.Count > 0 || files.Any(item => item.MediaType == "application/pdf") ? "File"
            : files.Any(item => item.MediaType.StartsWith("image/", StringComparison.Ordinal)) ? "Image" : text.Length > 0 ? "Text" : "Data";
        var title = files.Count == 1 ? files[0].Name : files.Count > 1 ? files.Count + " files" : paths.Count > 0 ? Path.GetFileName(paths[0])
            : text.Length > 0 ? string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Trim() : "Clipboard data";
        if (title.Length > 100) title = title[..99] + "…";
        if (paths.Count > files.Count)
        {
            var index = formats.FindIndex(item => item.Name == "FileDrop");
            if (index >= 0) formats[index] = formats[index] with { Notice = $"{paths.Count - files.Count} files were unavailable, folders, or over the 32 MB limit. Raw paths are retained." };
        }
        return new(title, kind, text, formats.ToArray(), files.ToArray());
    }

    internal static string? Text(ClipboardFormatData? format)
    {
        if (format?.Bytes == null) return null;
        var bytes = format.Bytes.AsSpan(0, Math.Min(format.Bytes.Length, format.Name == "UnicodeText" ? 128_000 : 64_000));
        return (format.Name == "UnicodeText" ? Encoding.Unicode.GetString(bytes[..(bytes.Length - bytes.Length % 2)])
            : Encoding.UTF8.GetString(bytes)).TrimEnd('\0');
    }

    internal static string RawPreview(string name, byte[] bytes)
    {
        if (name == "UnicodeText") return Text(new(name, bytes))!;
        if (name is "Text" or "OEMText" || name.Contains("HTML", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Rich Text", StringComparison.OrdinalIgnoreCase) || name.Contains("json", StringComparison.OrdinalIgnoreCase))
            return Encoding.UTF8.GetString(bytes.AsSpan(0, Math.Min(bytes.Length, 128_000))).TrimEnd('\0');
        var output = new StringBuilder();
        for (var offset = 0; offset < Math.Min(bytes.Length, 16 * 1024); offset += 16)
        {
            output.Append(offset.ToString("X8")).Append("  ");
            var line = bytes.AsSpan(offset, Math.Min(16, bytes.Length - offset));
            for (var index = 0; index < 16; index++) output.Append(index < line.Length ? line[index].ToString("X2") + " " : "   ");
            output.Append(' ');
            foreach (var value in line) output.Append(value is >= 32 and < 127 ? (char)value : '.');
            output.AppendLine();
        }
        if (bytes.Length > 16 * 1024) output.AppendLine("Preview limited to 16 KB. Save raw data to keep all bytes.");
        return output.ToString();
    }

    internal static string RawExtension(string name) => name switch
    { "UnicodeText" => ".txt", "PNG" => ".png", "Dib" or "DibV5" => ".dib", _ when name.Contains("HTML", StringComparison.OrdinalIgnoreCase) => ".html",
      _ when name.Contains("Rich Text", StringComparison.OrdinalIgnoreCase) => ".rtf", _ when name.Contains("pdf", StringComparison.OrdinalIgnoreCase) => ".pdf", _ => ".bin" };

    internal static void Restore(ClipboardEntry entry)
    {
        var data = new List<ClipboardFormatData>();
        foreach (var format in entry.Formats.Where(item => item.Size > 0 && item.Name != "FileDrop"))
            data.Add(new(format.Name, DockClipboardStore.ReadPayload(entry.Id, format.Key)));
        if (entry.Kind == "Image" && !data.Any(item => item.Name is "Dib" or "DibV5") && entry.Files.FirstOrDefault(item => item.MediaType.StartsWith("image/")) is { } image)
        {
            var bytes = DockClipboardStore.ReadPayload(entry.Id, image.Key);
            data.Add(new("DibV5", DibFromImage(bytes)));
            if (image.MediaType == "image/png" && data.All(item => item.Name != "PNG")) data.Add(new("PNG", bytes));
        }
        else if (entry.Kind != "Image" && entry.Files.Length > 0)
        {
            var paths = entry.Files.Select(file => DockClipboardStore.Materialize(entry.Id, file)).ToArray();
            data.Add(new("FileDrop", FileDropBytes(paths)));
        }
        data.Add(new(OwnMarker, Encoding.Unicode.GetBytes(entry.Id.ToString("N") + "\0")));
        WriteFormats(data);
    }

    internal static void WriteFormats(IEnumerable<ClipboardFormatData> formats)
    {
        var allocated = new List<(uint Format, nint Handle)>();
        try
        {
            foreach (var item in formats.Where(item => item.Bytes is { Length: > 0 }))
            {
                var id = FormatId(item.Name);
                if (id == 0) continue;
                var handle = GlobalAlloc(0x0002, (nuint)item.Bytes!.Length);
                var target = handle != 0 ? GlobalLock(handle) : 0;
                if (target == 0) { if (handle != 0) GlobalFree(handle); throw new IOException("Clipboard memory is unavailable."); }
                try { Marshal.Copy(item.Bytes, 0, target, item.Bytes.Length); } finally { GlobalUnlock(handle); }
                allocated.Add((id, handle));
            }
            if (allocated.Count <= 1) throw new InvalidOperationException("This item has no restorable clipboard data.");
            var owner = CreateWindowExW(0, "STATIC", "Windows Dock clipboard writer", 0, 0, 0, 0, 0, new nint(-3), 0, 0, 0);
            if (owner == 0) throw new ExternalException("Could not create the clipboard owner.");
            try
            {
                if (!OpenClipboard(owner)) throw new ExternalException("The clipboard is busy. Try again.");
                try
                {
                    if (!EmptyClipboard()) throw new ExternalException("Could not replace the clipboard.");
                    var written = 0;
                    for (var index = 0; index < allocated.Count; index++)
                    {
                        var value = allocated[index];
                        if (SetClipboardData(value.Format, value.Handle) == 0) continue;
                        allocated[index] = (value.Format, 0); written++;
                    }
                    if (written == 0) throw new ExternalException("Could not restore this clipboard item.");
                }
                finally { CloseClipboard(); }
            }
            finally { DestroyWindow(owner); }
        }
        finally { foreach (var item in allocated) if (item.Handle != 0) GlobalFree(item.Handle); }
    }

    internal static byte[] FileDropBytes(IEnumerable<string> paths)
    {
        var names = Encoding.Unicode.GetBytes(string.Join('\0', paths) + "\0\0");
        var result = new byte[20 + names.Length]; BinaryPrimitives.WriteInt32LittleEndian(result, 20);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(16), 1); names.CopyTo(result, 20); return result;
    }

    internal static byte[] PngFromDib(byte[] dib)
    {
        if (dib.Length < 40) throw new InvalidDataException("The bitmap header is incomplete.");
        var header = BinaryPrimitives.ReadInt32LittleEndian(dib);
        if (header < 40 || header > dib.Length) throw new InvalidDataException("The bitmap header is unsupported.");
        var width = BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(4)); var height = BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(8));
        if (width < 1 || height == 0 || Math.Abs((long)height) * width > 16_000_000) throw new InvalidDataException("The bitmap exceeds the preview limit.");
        var bits = BinaryPrimitives.ReadUInt16LittleEndian(dib.AsSpan(14)); var compression = BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(16));
        var colors = BinaryPrimitives.ReadInt32LittleEndian(dib.AsSpan(32));
        if (colors < 0 || colors > 65536) throw new InvalidDataException("The bitmap palette is invalid.");
        if (colors == 0 && bits <= 8) colors = 1 << bits;
        var masks = header == 40 && compression is 3 or 6 ? compression == 6 ? 16 : 12 : 0;
        var offset = checked(14 + header + masks + colors * 4);
        if (offset > dib.Length + 14) throw new InvalidDataException("The bitmap pixels are incomplete.");
        var bmp = new byte[dib.Length + 14]; bmp[0] = (byte)'B'; bmp[1] = (byte)'M';
        BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(2), bmp.Length); BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(10), offset); dib.CopyTo(bmp, 14);
        using var source = new MemoryStream(bmp); var frame = BitmapDecoder.Create(source, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(frame)); using var target = new MemoryStream(); encoder.Save(target); return target.ToArray();
    }

    internal static byte[] DibFromImage(byte[] bytes)
    {
        using var source = new MemoryStream(bytes);
        var frame = BitmapDecoder.Create(source, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        if ((long)frame.PixelWidth * frame.PixelHeight > 16_000_000) throw new InvalidDataException("The image exceeds the clipboard limit.");
        var image = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0); var stride = checked(image.PixelWidth * 4);
        var pixels = new byte[checked(stride * image.PixelHeight)]; image.CopyPixels(pixels, stride, 0);
        var dib = new byte[124 + pixels.Length]; BinaryPrimitives.WriteInt32LittleEndian(dib, 124);
        BinaryPrimitives.WriteInt32LittleEndian(dib.AsSpan(4), image.PixelWidth); BinaryPrimitives.WriteInt32LittleEndian(dib.AsSpan(8), -image.PixelHeight);
        BinaryPrimitives.WriteInt16LittleEndian(dib.AsSpan(12), 1); BinaryPrimitives.WriteInt16LittleEndian(dib.AsSpan(14), 32);
        BinaryPrimitives.WriteInt32LittleEndian(dib.AsSpan(16), 3); BinaryPrimitives.WriteInt32LittleEndian(dib.AsSpan(20), pixels.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(dib.AsSpan(40), 0x00FF0000); BinaryPrimitives.WriteUInt32LittleEndian(dib.AsSpan(44), 0x0000FF00);
        BinaryPrimitives.WriteUInt32LittleEndian(dib.AsSpan(48), 0x000000FF); BinaryPrimitives.WriteUInt32LittleEndian(dib.AsSpan(52), 0xFF000000);
        BinaryPrimitives.WriteUInt32LittleEndian(dib.AsSpan(56), 0x73524742); pixels.CopyTo(dib, 124); return dib;
    }

    private static byte[]? ReadGlobal(nint handle, long limit)
    {
        if (handle == 0) return null; var size = GlobalSize(handle);
        if (size == 0 || size > (nuint)Math.Max(0, limit)) return null;
        var pointer = GlobalLock(handle); if (pointer == 0) return null;
        try { var bytes = new byte[(int)size]; Marshal.Copy(pointer, bytes, 0, bytes.Length); return bytes; }
        finally { GlobalUnlock(handle); }
    }
    private static string FormatName(uint id)
    {
        var known = id switch { 1 => "Text", 2 => "Bitmap", 3 => "MetafilePicture", 6 => "TIFF", 7 => "OEMText", 8 => "Dib", 9 => "Palette", 13 => "UnicodeText", 14 => "EnhancedMetafile", 15 => "FileDrop", 16 => "Locale", 17 => "DibV5", _ => null };
        if (known != null) return known; var text = new StringBuilder(256); return GetClipboardFormatNameW(id, text, text.Capacity) > 0 ? text.ToString() : "Format #" + id;
    }
    private static uint FormatId(string name) => name switch { "Text" => 1, "TIFF" => 6, "OEMText" => 7, "Dib" => 8, "UnicodeText" => 13, "FileDrop" => 15, "Locale" => 16, "DibV5" => 17, _ when name.StartsWith("Format #", StringComparison.Ordinal) => 0, _ => RegisterClipboardFormatW(name) };
    private static Task<T> OnSta<T>(Func<T> action)
    {
        var task = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => { try { task.SetResult(action()); } catch (Exception error) { task.SetException(error); } }) { IsBackground = true, Name = "Clipboard capture" };
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); return task.Task;
    }

    [DllImport("user32")] private static extern bool OpenClipboard(nint owner);
    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)] private static extern nint CreateWindowExW(uint exStyle, string className, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint module, nint parameter);
    [DllImport("user32")] private static extern bool DestroyWindow(nint window);
    [DllImport("user32")] private static extern bool CloseClipboard();
    [DllImport("user32")] private static extern bool EmptyClipboard();
    [DllImport("user32")] private static extern uint EnumClipboardFormats(uint previous);
    [DllImport("user32")] private static extern nint GetClipboardData(uint format);
    [DllImport("user32")] private static extern nint SetClipboardData(uint format, nint handle);
    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)] private static extern int GetClipboardFormatNameW(uint format, StringBuilder name, int capacity);
    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)] private static extern uint RegisterClipboardFormatW(string name);
    [DllImport("kernel32")] private static extern nint GlobalAlloc(uint flags, nuint bytes);
    [DllImport("kernel32")] private static extern nint GlobalFree(nint handle);
    [DllImport("kernel32")] private static extern nuint GlobalSize(nint handle);
    [DllImport("kernel32")] private static extern nint GlobalLock(nint handle);
    [DllImport("kernel32")] private static extern bool GlobalUnlock(nint handle);
    [DllImport("shell32", CharSet = CharSet.Unicode, ExactSpelling = true)] private static extern uint DragQueryFileW(nint drop, uint index, StringBuilder? name, uint capacity);
}
