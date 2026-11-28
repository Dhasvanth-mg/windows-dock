using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace WindowsDock;

internal sealed record ClipboardFormatData(string Name, byte[]? Bytes, string? Notice = null);
internal sealed record ClipboardFileData(string Name, byte[] Bytes, string MediaType);
internal sealed record ClipboardCapture(string Title, string Kind, string Text,
    ClipboardFormatData[] Formats, ClipboardFileData[] Files);
internal sealed record ClipboardFormatInfo(string Key, string Name, long Size, string? Notice);
internal sealed record ClipboardFileInfo(string Key, string Name, string MediaType, long Size);
internal sealed record ClipboardEntry(Guid Id, string Title, string Kind, string Text, DateTimeOffset At, long Size,
    ClipboardFormatInfo[] Formats, ClipboardFileInfo[] Files, bool Pinned = false, bool Shelved = false, string Tags = "");
internal sealed record ClipboardPreferences(bool Recording = true);

internal static class DockClipboardStore
{
    internal const int MaxItemBytes = 32 * 1024 * 1024;
    internal const int HistoryLimit = 100;
    internal const long HistoryBytes = 128 * 1024 * 1024;
    internal static string DatabasePath => DockData.FilePath("clipboard-shelf.db");
    internal static ClipboardPreferences Preferences => DockData.Read<ClipboardPreferences>("clipboard-history-settings.json") ?? new();
    internal static void SetRecording(bool value) => DockData.Save("clipboard-history-settings.json", new ClipboardPreferences(value));

    internal static ClipboardEntry Save(ClipboardCapture capture, bool shelf = false, bool pinned = false)
    {
        var total = capture.Formats.Where(item => item.Bytes != null).Select(item => item.Bytes!).Concat(capture.Files.Select(item => item.Bytes))
            .Distinct<byte[]>(ReferenceEqualityComparer.Instance).Sum(item => (long)item.Length);
        if (total is < 1 or > MaxItemBytes) throw new ArgumentException("Choose clipboard content or files up to 32 MB in total.");
        if (capture.Formats.Length > 64 || capture.Files.Length > 16) throw new ArgumentException("Choose at most 16 files.");
        using var db = Store.Open();
        using var fingerprint = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, db.Key);
        foreach (var format in capture.Formats.OrderBy(item => item.Name, StringComparer.Ordinal))
        {
            fingerprint.AppendData(Encoding.UTF8.GetBytes(format.Name + "\0"));
            if (format.Bytes != null) fingerprint.AppendData(SHA256.HashData(format.Bytes));
        }
        foreach (var file in capture.Files)
        {
            fingerprint.AppendData(Encoding.UTF8.GetBytes(SafeName(file.Name) + "\0"));
            fingerprint.AppendData(SHA256.HashData(file.Bytes));
        }
        var digest = fingerprint.GetHashAndReset();
        using var transaction = db.Connection.BeginTransaction();
        using var duplicate = db.Command("SELECT id FROM items WHERE digest=$hash", ("$hash", digest));
        duplicate.Transaction = transaction;
        if (duplicate.ExecuteScalar() is string savedId)
        {
            using var touch = db.Command("UPDATE items SET captured=$at, shelf=MAX(shelf,$shelf), pinned=MAX(pinned,$pin) WHERE id=$id",
                ("$at", DateTimeOffset.UtcNow.UtcTicks), ("$shelf", shelf ? 1 : 0), ("$pin", pinned ? 1 : 0), ("$id", savedId));
            touch.Transaction = transaction; touch.ExecuteNonQuery(); transaction.Commit();
            return Get(Guid.ParseExact(savedId, "N"))!;
        }
        var id = Guid.NewGuid();
        var entry = new ClipboardEntry(id, Crop(capture.Title, 200), capture.Kind, Crop(capture.Text, 8000), DateTimeOffset.UtcNow, total,
            capture.Formats.Select((format, index) => new ClipboardFormatInfo("raw-" + index, format.Name, format.Bytes?.LongLength ?? 0, format.Notice)).ToArray(),
            capture.Files.Select((file, index) => new ClipboardFileInfo(Array.FindIndex(capture.Formats, format => ReferenceEquals(format.Bytes, file.Bytes)) is var shared && shared >= 0 ? "raw-" + shared : "file-" + index,
                SafeName(file.Name), file.MediaType, file.Bytes.LongLength)).ToArray(), pinned, shelf);
        using var insert = db.Command("INSERT INTO items(id,digest,captured,size,pinned,shelf,metadata) VALUES($id,$hash,$at,$size,$pin,$shelf,$meta)",
            ("$id", id.ToString("N")), ("$hash", digest), ("$at", entry.At.UtcTicks), ("$size", total), ("$pin", pinned ? 1 : 0),
            ("$shelf", shelf ? 1 : 0), ("$meta", db.Encrypt(id.ToString("N"), JsonSerializer.SerializeToUtf8Bytes(entry))));
        insert.Transaction = transaction; insert.ExecuteNonQuery();
        for (var index = 0; index < capture.Formats.Length; index++)
            if (capture.Formats[index].Bytes is { } bytes) Put("raw-" + index, bytes);
        for (var index = 0; index < capture.Files.Length; index++)
            if (entry.Files[index].Key.StartsWith("file-", StringComparison.Ordinal)) Put(entry.Files[index].Key, capture.Files[index].Bytes);
        transaction.Commit();
        Prune(db);
        return entry;

        void Put(string key, byte[] bytes)
        {
            using var payload = db.Command("INSERT INTO payloads(item,slot,bytes) VALUES($id,$slot,$bytes)", ("$id", id.ToString("N")),
                ("$slot", key), ("$bytes", db.Encrypt(id.ToString("N") + ":" + key, bytes)));
            payload.Transaction = transaction; payload.ExecuteNonQuery();
        }
    }

    internal static ClipboardEntry[] List(bool shelfOnly = false, string query = "")
    {
        if (!File.Exists(DatabasePath)) return [];
        using var db = Store.Open();
        using var command = db.Command("SELECT id,metadata,captured,pinned,shelf FROM items " + (shelfOnly ? "WHERE shelf=1 " : "") +
            "ORDER BY pinned DESC,captured DESC LIMIT 600");
        using var reader = command.ExecuteReader();
        var found = new List<ClipboardEntry>();
        while (reader.Read())
        {
            var item = ReadEntry(db, reader);
            if (query.Trim().Length == 0 || (item.Title + " " + item.Text + " " + item.Tags + " " +
                string.Join(" ", item.Files.Select(file => file.Name))).Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)) found.Add(item);
        }
        return found.ToArray();
    }

    internal static ClipboardEntry? Get(Guid id)
    {
        if (!File.Exists(DatabasePath)) return null;
        using var db = Store.Open();
        using var command = db.Command("SELECT id,metadata,captured,pinned,shelf FROM items WHERE id=$id", ("$id", id.ToString("N")));
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadEntry(db, reader) : null;
    }

    private static ClipboardEntry ReadEntry(Store db, SqliteDataReader reader)
    {
        var clear = db.Decrypt(reader.GetString(0), (byte[])reader[1]);
        try
        {
            return (JsonSerializer.Deserialize<ClipboardEntry>(clear) ?? throw new InvalidDataException("Clipboard entry is unreadable.")) with
            { At = new DateTimeOffset(reader.GetInt64(2), TimeSpan.Zero), Pinned = reader.GetBoolean(3), Shelved = reader.GetBoolean(4) };
        }
        finally { CryptographicOperations.ZeroMemory(clear); }
    }

    internal static byte[] ReadPayload(Guid id, string key)
    {
        using var db = Store.Open();
        using var command = db.Command("SELECT bytes FROM payloads WHERE item=$id AND slot=$slot", ("$id", id.ToString("N")), ("$slot", key));
        return command.ExecuteScalar() is byte[] bytes ? db.Decrypt(id.ToString("N") + ":" + key, bytes)
            : throw new FileNotFoundException("This clipboard format was not retained.");
    }

    internal static void Mark(Guid id, bool? pinned = null, bool? shelf = null)
    {
        using var db = Store.Open();
        using var command = db.Command("UPDATE items SET pinned=COALESCE($pin,pinned),shelf=COALESCE($shelf,shelf) WHERE id=$id",
            ("$pin", pinned is { } pin ? pin ? 1 : 0 : DBNull.Value), ("$shelf", shelf is { } keep ? keep ? 1 : 0 : DBNull.Value), ("$id", id.ToString("N")));
        command.ExecuteNonQuery();
    }

    internal static void Rename(Guid id, string title, string tags)
    {
        var item = Get(id) ?? throw new FileNotFoundException("The shelf item is no longer available.");
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Enter a name.");
        using var db = Store.Open();
        using var command = db.Command("UPDATE items SET metadata=$meta WHERE id=$id", ("$id", id.ToString("N")),
            ("$meta", db.Encrypt(id.ToString("N"), JsonSerializer.SerializeToUtf8Bytes(item with { Title = Crop(title.Trim(), 200), Tags = Crop(tags.Trim(), 1000) }))));
        command.ExecuteNonQuery();
    }

    internal static void Remove(Guid id)
    {
        using var db = Store.Open();
        using var command = db.Command("DELETE FROM items WHERE id=$id", ("$id", id.ToString("N"))); command.ExecuteNonQuery();
    }

    internal static void ClearHistory()
    {
        using var db = Store.Open();
        using var command = db.Command("DELETE FROM items WHERE pinned=0 AND shelf=0"); command.ExecuteNonQuery();
    }

    private static void Prune(Store db)
    {
        using (var trim = db.Command("DELETE FROM items WHERE id IN (SELECT id FROM items WHERE pinned=0 AND shelf=0 ORDER BY captured DESC LIMIT -1 OFFSET $limit)", ("$limit", HistoryLimit))) trim.ExecuteNonQuery();
        for (var index = 0; index < HistoryLimit + 1; index++)
        {
            using var size = db.Command("SELECT COALESCE(SUM(size),0) FROM items WHERE pinned=0 AND shelf=0");
            if (Convert.ToInt64(size.ExecuteScalar()) <= HistoryBytes) break;
            using var remove = db.Command("DELETE FROM items WHERE id=(SELECT id FROM items WHERE pinned=0 AND shelf=0 ORDER BY captured LIMIT 1)");
            if (remove.ExecuteNonQuery() == 0) break;
        }
    }

    internal static ClipboardEntry Import(string path)
    {
        using var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (source.Length is < 1 or > MaxItemBytes) throw new ArgumentException("Choose a file between 1 byte and 32 MB.");
        var bytes = new byte[(int)source.Length]; source.ReadExactly(bytes);
        var name = SafeName(Path.GetFileName(path));
        return Save(new(name, MediaType(name).StartsWith("image/") ? "Image" : "File", "", [], [new(name, bytes, MediaType(name))]), shelf: true);
    }

    internal static void MigratePins()
    {
        CleanupMaterialized();
        if (DockData.Read<bool>("clipboard-pins-migrated.json")) return;
        var pins = DockData.Read<LegacyPin[]>("clipboard-pins.json") ?? [];
        foreach (var pin in pins.Take(20).Reverse())
        {
            if (pin.Text is { Length: > 0 and <= 32_000 } text)
                Save(new(pin.Label, "Text", text, [new("UnicodeText", Encoding.Unicode.GetBytes(text + "\0"))], []), pinned: true);
            else if (pin.Image is { } name && Path.GetFileName(name) == name && Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out _))
            {
                var path = DockData.FilePath(Path.Combine("clipboard-images", name));
                if (!File.Exists(path) || new FileInfo(path).Length > MaxItemBytes) continue;
                var bytes = File.ReadAllBytes(path);
                Save(new(pin.Label, "Image", "", [new("PNG", bytes)], [new("Clipboard image.png", bytes, "image/png")]), pinned: true);
            }
        }
        DockData.Save("clipboard-pins-migrated.json", true);
    }
    private sealed record LegacyPin(string Label, string? Text, string? Image);

    private static void CleanupMaterialized()
    {
        var root = DockData.FilePath("clipboard-open");
        if (!Directory.Exists(root)) return;
        foreach (var directory in new DirectoryInfo(root).EnumerateDirectories())
        {
            if (!Guid.TryParseExact(directory.Name, "N", out _) || directory.Attributes.HasFlag(FileAttributes.ReparsePoint) ||
                directory.LastWriteTimeUtc > DateTime.UtcNow.AddDays(-7)) continue;
            foreach (var file in directory.EnumerateFiles())
                try { if (!file.Attributes.HasFlag(FileAttributes.ReparsePoint)) file.Delete(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            try { directory.Delete(false); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    internal static void Export(Guid id, string key, string destination)
    {
        var bytes = ReadPayload(id, key);
        try { WriteExport(destination, bytes); }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }

    internal static void ExportText(Guid id, ClipboardFormatInfo format, string destination)
    {
        var bytes = ReadPayload(id, format.Key);
        try
        {
            var text = (format.Name == "UnicodeText" ? Encoding.Unicode.GetString(bytes.AsSpan(0, bytes.Length - bytes.Length % 2)) : Encoding.UTF8.GetString(bytes)).TrimEnd('\0');
            WriteExport(destination, Encoding.UTF8.GetBytes(text));
        }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }
    private static void WriteExport(string destination, byte[] bytes)
    {
        var path = Path.GetFullPath(destination);
        var pending = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { File.WriteAllBytes(pending, bytes); File.Move(pending, path, true); }
        finally { if (File.Exists(pending)) File.Delete(pending); }
    }

    internal static string Materialize(Guid id, ClipboardFileInfo file)
    {
        var folder = DockData.FilePath(Path.Combine("clipboard-open", id.ToString("N")));
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, file.Key + "-" + SafeName(file.Name));
        Export(id, file.Key, path);
        return path;
    }

    internal static string SafeName(string name)
    {
        var result = Path.GetFileName(name.Replace('\\', '/')).Trim().TrimEnd('.');
        result = string.Concat(result.Select(character => Path.GetInvalidFileNameChars().Contains(character) || char.IsControl(character) ? '_' : character));
        if (result.Length == 0 || result is "." or "..") result = "Clipboard file.bin";
        if (new[] { "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "LPT1", "LPT2", "LPT3" }.Contains(Path.GetFileNameWithoutExtension(result), StringComparer.OrdinalIgnoreCase)) result = "file-" + result;
        if (result.Length > 150) result = result[..120] + Path.GetExtension(result)[..Math.Min(Path.GetExtension(result).Length, 20)];
        return result;
    }

    internal static string MediaType(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    { ".png" => "image/png", ".jpg" or ".jpeg" => "image/jpeg", ".gif" => "image/gif", ".bmp" => "image/bmp", ".webp" => "image/webp",
      ".pdf" => "application/pdf", ".txt" or ".md" or ".json" or ".csv" => "text/plain", _ => "application/octet-stream" };

    private static string Crop(string text, int length) => text.Length <= length ? text : text[..length];

    private sealed class Store(SqliteConnection connection, byte[] key) : IDisposable
    {
        internal SqliteConnection Connection => connection;
        internal byte[] Key => key;
        internal static Store Open()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
            var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = DatabasePath, Pooling = false, DefaultTimeout = 5, ForeignKeys = true }.ConnectionString);
            byte[]? key = null;
            try
            {
                connection.Open();
                using var init = connection.CreateCommand();
                init.CommandText = """
                    PRAGMA secure_delete=ON;
                    CREATE TABLE IF NOT EXISTS vault_key(id INTEGER PRIMARY KEY CHECK(id=1), protected BLOB NOT NULL);
                    CREATE TABLE IF NOT EXISTS items(id TEXT PRIMARY KEY,digest BLOB UNIQUE NOT NULL,captured INTEGER NOT NULL,size INTEGER NOT NULL,pinned INTEGER NOT NULL,shelf INTEGER NOT NULL,metadata BLOB NOT NULL);
                    CREATE TABLE IF NOT EXISTS payloads(item TEXT NOT NULL REFERENCES items(id) ON DELETE CASCADE,slot TEXT NOT NULL,bytes BLOB NOT NULL,PRIMARY KEY(item,slot));
                    CREATE INDEX IF NOT EXISTS items_captured ON items(captured);
                    """;
                init.ExecuteNonQuery();
                using var transaction = connection.BeginTransaction();
                using var read = connection.CreateCommand(); read.Transaction = transaction;
                read.CommandText = "SELECT protected FROM vault_key WHERE id=1";
                if (read.ExecuteScalar() is byte[] saved)
                    key = ProtectedData.Unprotect(saved, "WindowsDock.ClipboardShelf.v1"u8.ToArray(), DataProtectionScope.CurrentUser);
                else
                {
                    key = RandomNumberGenerator.GetBytes(32);
                    using var write = connection.CreateCommand(); write.Transaction = transaction;
                    write.CommandText = "INSERT INTO vault_key(id,protected) VALUES(1,$key)";
                    write.Parameters.AddWithValue("$key", ProtectedData.Protect(key, "WindowsDock.ClipboardShelf.v1"u8.ToArray(), DataProtectionScope.CurrentUser)); write.ExecuteNonQuery();
                }
                transaction.Commit();
                if (key.Length != 32) throw new CryptographicException("Clipboard storage key is unavailable.");
                return new(connection, key);
            }
            catch { if (key != null) CryptographicOperations.ZeroMemory(key); connection.Dispose(); throw; }
        }
        internal SqliteCommand Command(string sql, params (string Key, object Value)[] values)
        {
            var command = connection.CreateCommand(); command.CommandText = sql;
            foreach (var value in values) command.Parameters.AddWithValue(value.Key, value.Value);
            return command;
        }
        internal byte[] Encrypt(string context, byte[] bytes)
        {
            var result = new byte[28 + bytes.Length]; RandomNumberGenerator.Fill(result.AsSpan(0, 12));
            using var cipher = new AesGcm(key, 16);
            cipher.Encrypt(result.AsSpan(0, 12), bytes, result.AsSpan(28), result.AsSpan(12, 16), Encoding.UTF8.GetBytes(context));
            return result;
        }
        internal byte[] Decrypt(string context, byte[] bytes)
        {
            if (bytes.Length < 28) throw new InvalidDataException("Clipboard data is unreadable.");
            var result = new byte[bytes.Length - 28];
            using var cipher = new AesGcm(key, 16);
            cipher.Decrypt(bytes.AsSpan(0, 12), bytes.AsSpan(28), bytes.AsSpan(12, 16), result, Encoding.UTF8.GetBytes(context));
            return result;
        }
        public void Dispose() { CryptographicOperations.ZeroMemory(key); connection.Dispose(); }
    }
}
