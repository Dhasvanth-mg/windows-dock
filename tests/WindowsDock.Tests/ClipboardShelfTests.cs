using System.IO;
using System.Text;
using Microsoft.Data.Sqlite;
using Xunit;

namespace WindowsDock.Tests;

[Collection("DockData")]
public sealed class ClipboardShelfTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "windows-dock-clipboard-" + Guid.NewGuid().ToString("N"));
    public ClipboardShelfTests() => DockData.RootOverride = Path.Combine(root, "data");
    public void Dispose() { DockData.RootOverride = null; if (Directory.Exists(root)) Directory.Delete(root, true); }
    private static ClipboardCapture Text(string value) => new(value, "Text", value,
        [new("UnicodeText", Encoding.Unicode.GetBytes(value + "\0")), new("HTML Format", Encoding.UTF8.GetBytes("<b>" + value + "</b>"))], []);

    [Fact]
    public void KeepsRawFormatsAndDeduplicatesWithoutResettingPinsOrShelf()
    {
        var first = DockClipboardStore.Save(Text("glacier-window"));
        DockClipboardStore.Mark(first.Id, pinned: true, shelf: true);
        var again = DockClipboardStore.Save(Text("glacier-window"));
        Assert.Equal(first.Id, again.Id); Assert.True(again.Pinned); Assert.True(again.Shelved);
        Assert.Single(DockClipboardStore.List()); Assert.Single(DockClipboardStore.List(true, "glacier"));
        Assert.Equal("<b>glacier-window</b>", Encoding.UTF8.GetString(DockClipboardStore.ReadPayload(first.Id, first.Formats[1].Key)));
        var disk = File.ReadAllBytes(DockClipboardStore.DatabasePath);
        Assert.False(Encoding.UTF8.GetString(disk).Contains("glacier-window", StringComparison.Ordinal));
        Assert.False(Encoding.Unicode.GetString(disk).Contains("glacier-window", StringComparison.Ordinal));
    }

    [Fact]
    public void ImportedDocumentSurvivesTheOriginalAndExportsExactBytes()
    {
        Directory.CreateDirectory(root); var source = Path.Combine(root, "notes.pdf");
        var bytes = "%PDF-1.7\nindependent document bytes\n%%EOF"u8.ToArray(); File.WriteAllBytes(source, bytes);
        var entry = DockClipboardStore.Import(source); File.Delete(source);
        Assert.True(entry.Shelved); Assert.Equal("application/pdf", entry.Files[0].MediaType);
        var output = Path.Combine(root, "saved.pdf"); DockClipboardStore.Export(entry.Id, entry.Files[0].Key, output);
        Assert.Equal(bytes, File.ReadAllBytes(output));
        var owned = DockClipboardStore.Materialize(entry.Id, entry.Files[0]);
        Assert.StartsWith(Path.GetFullPath(DockData.Root), owned); Assert.Equal(bytes, File.ReadAllBytes(owned));
    }

    [Fact]
    public void RecentHistoryIsBoundedAndClearPreservesPinnedAndShelfItems()
    {
        var pin = DockClipboardStore.Save(Text("pinned"), pinned: true);
        var shelf = DockClipboardStore.Save(Text("shelf"), shelf: true);
        for (var index = 0; index < 105; index++) DockClipboardStore.Save(Text("entry " + index));
        Assert.Equal(102, DockClipboardStore.List().Length);
        Assert.Empty(DockClipboardStore.List(false, "entry 0"));
        DockClipboardStore.ClearHistory();
        Assert.Equal(2, DockClipboardStore.List().Length);
        Assert.NotNull(DockClipboardStore.Get(pin.Id)); Assert.NotNull(DockClipboardStore.Get(shelf.Id));
    }

    [Fact]
    public void NameAndTagChangesPersistAndRemovingShelfDoesNotDeleteHistory()
    {
        var entry = DockClipboardStore.Save(Text("capture"), shelf: true);
        DockClipboardStore.Rename(entry.Id, "Class notes", "university archive");
        Assert.Equal("Class notes", Assert.Single(DockClipboardStore.List(true, "archive")).Title);
        DockClipboardStore.Mark(entry.Id, shelf: false);
        Assert.Empty(DockClipboardStore.List(true)); Assert.NotNull(DockClipboardStore.Get(entry.Id));
        DockClipboardStore.Remove(entry.Id); Assert.Empty(DockClipboardStore.List());
    }

    [Fact]
    public void LegacyPinsMigrateOnceAndRecordingChoiceIsRemembered()
    {
        DockData.Save("clipboard-pins.json", new[] { new { Label = "Kept pin", Text = "older text", Image = (string?)null } });
        DockClipboardStore.MigratePins(); DockClipboardStore.MigratePins();
        Assert.True(Assert.Single(DockClipboardStore.List()).Pinned);
        DockClipboardStore.SetRecording(false); Assert.False(DockClipboardStore.Preferences.Recording);
        DockClipboardStore.SetRecording(true); Assert.True(DockClipboardStore.Preferences.Recording);
    }

    [Fact]
    public void BinaryRawPreviewIsBoundedAndNamesCannotEscapeOwnedStorage()
    {
        var binary = new byte[20000]; binary[0] = 0xFF;
        Assert.StartsWith("00000000  FF", DockClipboardCapture.RawPreview("Custom bytes", binary));
        Assert.Contains("Preview limited", DockClipboardCapture.RawPreview("Custom bytes", binary));
        Assert.Equal("report.pdf", DockClipboardStore.SafeName("../../report.pdf"));
        Assert.Equal("file-CON.txt", DockClipboardStore.SafeName("CON.txt"));
        Assert.DoesNotContain('\\', DockClipboardStore.SafeName("..\\report.pdf"));
        var drop = DockClipboardCapture.FileDropBytes(new[] { "C:\\Docs\\report.pdf" });
        Assert.Equal(20, BitConverter.ToInt32(drop, 0)); Assert.Equal(1, BitConverter.ToInt32(drop, 16));
    }

    [Fact]
    public void SharedImagePayloadIsNotStoredTwiceAndTamperingIsDetected()
    {
        var bytes = new byte[] { 137, 80, 78, 71, 1, 2, 3 };
        var entry = DockClipboardStore.Save(new("Image", "Image", "", [new("PNG", bytes)], [new("image.png", bytes, "image/png")]));
        Assert.Equal(bytes.Length, entry.Size); Assert.Equal(entry.Formats[0].Key, entry.Files[0].Key);
        using var connection = new SqliteConnection("Data Source=" + DockClipboardStore.DatabasePath + ";Pooling=False"); connection.Open();
        using var command = connection.CreateCommand(); command.CommandText = "UPDATE payloads SET bytes=zeroblob(length(bytes))"; command.ExecuteNonQuery();
        Assert.Throws<System.Security.Cryptography.AuthenticationTagMismatchException>(() => DockClipboardStore.ReadPayload(entry.Id, entry.Files[0].Key));
    }

    [Fact]
    public void NativeListenerStoresChangesAndStopsWithoutAVisibleWindow()
    {
        using var listener = DockClipboardMonitor.Start(() => Text("native listener fixture"));
        Assert.True(SpinWait.SpinUntil(() => listener.IsListening, TimeSpan.FromSeconds(3)));
        Assert.True(SpinWait.SpinUntil(() => DockClipboardStore.List().Length == 1, TimeSpan.FromSeconds(3)));
        Assert.Equal("native listener fixture", Assert.Single(DockClipboardStore.List()).Text);
        listener.Dispose(); Assert.False(listener.IsListening);
    }

    [Fact]
    public void TextExportUsesUtf8WhileRawExportKeepsTheOriginalRepresentation()
    {
        const string text = "日本語 • café\nFull clipboard text";
        var entry = DockClipboardStore.Save(Text(text));
        Directory.CreateDirectory(root); var plain = Path.Combine(root, "plain.txt"); var raw = Path.Combine(root, "raw.bin");
        DockClipboardStore.ExportText(entry.Id, entry.Formats[0], plain); DockClipboardStore.Export(entry.Id, entry.Formats[0].Key, raw);
        Assert.Equal(text, File.ReadAllText(plain, Encoding.UTF8));
        Assert.Equal(Encoding.Unicode.GetBytes(text + "\0"), File.ReadAllBytes(raw));
    }
}
