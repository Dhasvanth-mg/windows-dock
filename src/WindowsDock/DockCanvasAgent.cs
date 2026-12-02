using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;

namespace WindowsDock;

internal static class DockCanvasAgent
{
    internal const string Guide = """
        canvas_create {name: board title, operations: optional array of edits below}. Creates a standalone canvas.
        canvas_edit {board: UUID from canvas_list, revision: exact revision from canvas_read, operations: array of 1 to 80 edits}
        Canvas edits: {op:"add",key:"local-name",kind:"Sticky|Text|Rectangle|Ellipse|Diamond|Arrow|Line|Frame|Chart|Table|Sticker",text:"...",x:0,y:0,width:180,height:132,color:"#E7BF68"}
        Add/update fields may also include fill (hex or "none"), border_color, border_width, rotation, route (Straight|Elbow|Curved), heads (None|End|Start|Both), from, to, frame. References are item UUIDs or keys of items added earlier in the batch.
        {op:"update",target:"item UUID or local key",text:"replacement",x:20,y:30,...} changes only supplied fields.
        {op:"move",targets:["item UUIDs or keys"],dx:20,dy:10}
        {op:"delete",targets:["item UUIDs or keys"]}
        {op:"group"|"ungroup",targets:["item UUIDs or keys"]}
        {op:"align",targets:["item UUIDs or keys"],alignment:"Left|Center|Right|Top|Middle|Bottom|HorizontalSpacing|VerticalSpacing"}
        {op:"rename",name:"new board title"}
        Read the current canvas before proposing edits. Preserve content the person did not ask to change. Locked items cannot be changed through these tools.
        """;

    internal static string Revision(DeskCanvas board) => Convert.ToHexString(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new { board.Name, board.Items })));

    internal static string List() => JsonSerializer.Serialize(DockDeskspaces.ListCanvases().Select(entry => new
    {
        id = entry.Canvas.Id, name = entry.Canvas.Name, deskspace = entry.SpaceName,
        items = entry.Canvas.Items.Length
    }));

    internal static string Read(string board, int offset = 0)
    {
        var entry = Locate(board);
        if (offset < 0 || offset > entry.Canvas.Items.Length) throw new ArgumentException("Use a valid canvas offset.");
        var rows = new List<object>();
        var length = 0;
        foreach (var item in entry.Canvas.Items.Skip(offset).Take(40))
        {
            var row = new
            {
                id = item.Id, kind = item.Kind.ToString(), text = item.Text, x = item.X, y = item.Y, width = item.Width, height = item.Height,
                color = item.Color, fill = item.Fill, border_color = item.BorderColor, border_width = item.BorderWidth,
                rotation = item.Rotation, from = item.From, to = item.To, frame = item.Frame, group = item.Group,
                locked = DockCanvasEditing.IsLocked(entry.Canvas, item), route = item.Route.ToString(), heads = item.Heads.ToString(), image = item.Image
            };
            var size = JsonSerializer.Serialize(row).Length;
            if (rows.Count > 0 && length + size > 32_000) break;
            rows.Add(row); length += size;
        }
        return JsonSerializer.Serialize(new
        {
            id = entry.Canvas.Id, name = entry.Canvas.Name, revision = Revision(entry.Canvas), total = entry.Canvas.Items.Length,
            offset, next_offset = offset + rows.Count < entry.Canvas.Items.Length ? offset + rows.Count : (int?)null, items = rows
        });
    }

    internal static DeskCanvasEntry Locate(string id) => Guid.TryParse(id, out var board) && DockDeskspaces.LocateCanvas(board) is { } found
        ? found : throw new ArgumentException("That canvas could not be found. Refresh the canvas list.");

    internal static DockAction Plan(string action, JsonElement args)
    {
        var create = action == "canvas_create";
        var entry = create ? null : Locate(DockActions.String(args, "board", 36));
        var before = entry?.Canvas ?? new DeskCanvas(Guid.NewGuid(), DockDeskspaces.Label(DockActions.String(args, "name", 100)), []);
        var expected = create ? null : DockActions.String(args, "revision", 64);
        if (!create && Revision(before) != expected) throw new InvalidOperationException("The canvas changed. Read it again before proposing edits.");
        var notes = new List<string>();
        var after = args.TryGetProperty("operations", out var operations) ? Edit(before, operations, notes) :
            create ? before : throw new ArgumentException("Provide canvas operations.");
        var preview = (create ? "Create canvas “" : "Edit canvas “") + after.Name + "”\n" + string.Join("\n\n", notes);
        return new(action, preview, token =>
        {
            token.ThrowIfCancellationRequested();
            if (create)
            {
                if (DockDeskspaces.LocateCanvas(after.Id) != null) throw new InvalidOperationException("This canvas was already created.");
                DockDeskspaces.ImportCanvas(after);
            }
            else
            {
                var current = Locate(before.Id.ToString());
                DockDeskspaces.ChangeCanvas(current.SpaceId, before.Id, saved => Revision(saved) == expected ?
                    after : throw new InvalidOperationException("The canvas changed after this proposal. Read it again before applying."));
            }
            return Task.FromResult($"{(create ? "Created" : "Updated")} canvas “{after.Name}” with {after.Items.Length} items. Existing-board edits can be undone from the canvas.");
        });
    }

    internal static DeskCanvas Edit(DeskCanvas before, JsonElement operations, List<string>? notes = null)
    {
        if (operations.ValueKind != JsonValueKind.Array || operations.GetArrayLength() is < 1 or > 80)
            throw new ArgumentException("A canvas batch needs 1 to 80 operations.");
        var board = before;
        var keys = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var op in operations.EnumerateArray())
        {
            if (op.ValueKind != JsonValueKind.Object) throw new ArgumentException("Every canvas edit must be an object.");
            var name = DockActions.String(op, "op", 12);
            if (name == "rename")
            {
                board = board with { Name = DockDeskspaces.Label(DockActions.String(op, "name", 100)) };
                notes?.Add("Rename board to “" + board.Name + "”");
                continue;
            }
            if (name == "add")
            {
                var kind = Choice<DeskItemKind>(op, "kind");
                if (kind is DeskItemKind.Image or DeskItemKind.Ink) throw new ArgumentException("Add pictures and drawings through the canvas. Agents can move and arrange existing ones.");
                var item = Patch(DockCanvas.Create(kind, 0, 0), op, Resolve);
                if (op.TryGetProperty("key", out _))
                {
                    var key = DockActions.String(op, "key", 40);
                    if (key.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-') || !keys.TryAdd(key, item.Id))
                        throw new ArgumentException("New item keys must be unique letters, digits and hyphens.");
                }
                if (item.Frame is { } frame) EnsureWritable([frame]);
                board = board with { Items = [.. board.Items, item] };
                notes?.Add("Add " + Describe(item) + "\n" + Fields(op));
            }
            else if (name == "update")
            {
                var id = Resolve(DockActions.String(op, "target", 40));
                EnsureWritable([id]);
                var item = board.Items.First(item => item.Id == id);
                var updated = Patch(item, op, Resolve);
                if (updated.Frame is { } frame) EnsureWritable([frame]);
                board = board with { Items = board.Items.Select(entry => entry.Id == id ? updated : entry).ToArray() };
                notes?.Add("Update " + Describe(item) + "\n" + Fields(op));
            }
            else
            {
                if (!op.TryGetProperty("targets", out var targets) || targets.ValueKind != JsonValueKind.Array || targets.GetArrayLength() is < 1 or > 500 ||
                    targets.EnumerateArray().Any(target => target.ValueKind != JsonValueKind.String))
                    throw new ArgumentException("Provide an array of canvas target IDs or new item keys.");
                var ids = targets.EnumerateArray().Select(target => Resolve(target.GetString()!)).ToArray();
                var affected = DockCanvasEditing.Selection(board, ids);
                if (name == "delete") affected.UnionWith(board.Items.Where(item =>
                    item.From is { } from && affected.Contains(from) || item.To is { } to && affected.Contains(to)).Select(item => item.Id));
                EnsureWritable(affected);
                var labels = string.Join(", ", board.Items.Where(item => ids.Contains(item.Id)).Select(Describe));
                board = name switch
                {
                    "move" => DockCanvasEditing.Move(board, ids, Number(op, "dx"), Number(op, "dy")),
                    "delete" => DockCanvasEditing.Delete(board, ids),
                    "group" => DockCanvasEditing.Group(board, ids),
                    "ungroup" => DockCanvasEditing.Group(board, ids, true),
                    "align" => DockCanvasEditing.Align(board, ids, Choice<CanvasAlignment>(op, "alignment")),
                    _ => throw new ArgumentException("That canvas operation is unavailable.")
                };
                notes?.Add(char.ToUpperInvariant(name[0]) + name[1..] + ": " + labels + "\n" + Fields(op));
            }
            DockCanvasArchive.Validate(board);
            if (board.Items.Where(item => item.From != null).Any(link => board.Items.Any(item =>
                (item.Id == link.From || item.Id == link.To) && item.From != null)))
                throw new ArgumentException("Connect shapes or notes rather than attaching a connector to another connector.");
        }
        return board;

        Guid Resolve(string value) => keys.TryGetValue(value, out var added) ? added :
            Guid.TryParse(value, out var id) && board.Items.Any(item => item.Id == id) ? id : throw new ArgumentException("A canvas target no longer exists.");
        void EnsureWritable(IEnumerable<Guid> ids)
        {
            foreach (var id in ids)
            {
                var item = board.Items.FirstOrDefault(item => item.Id == id) ?? throw new ArgumentException("A canvas item no longer exists.");
                if (DockCanvasEditing.IsLocked(board, item)) throw new ArgumentException("Unlock “" + item.Text + "” in the canvas before editing it.");
            }
        }
    }

    private static DeskBoardItem Patch(DeskBoardItem item, JsonElement op, Func<string, Guid> resolve)
    {
        foreach (var property in op.EnumerateObject())
        {
            var key = property.Name;
            item = key switch
            {
                "op" or "key" or "target" => item,
                "kind" => Choice<DeskItemKind>(op, key) == item.Kind ? item : throw new ArgumentException("Create a new item to change its type."),
                "text" => item with { Text = property.Value.ValueKind == JsonValueKind.String && property.Value.GetString()!.Length <= 12000 ?
                    property.Value.GetString()! : throw new ArgumentException("Canvas text must be at most 12,000 characters.") },
                "x" => item with { X = Number(op, key) }, "y" => item with { Y = Number(op, key) },
                "width" => item with { Width = Number(op, key) }, "height" => item with { Height = Number(op, key) },
                "rotation" => item with { Rotation = Number(op, key) }, "border_width" => item with { BorderWidth = Number(op, key) },
                "color" => item with { Color = Color(op, key, false) }, "fill" => item with { Fill = Color(op, key, true) },
                "border_color" => item with { BorderColor = Color(op, key, false) },
                "route" => item with { Route = Choice<DeskRoute>(op, key) }, "heads" => item with { Heads = Choice<DeskHeads>(op, key) },
                "from" => item with { From = resolve(DockActions.String(op, key, 40)) },
                "to" => item with { To = resolve(DockActions.String(op, key, 40)) },
                "frame" => item with { Frame = property.Value.ValueKind == JsonValueKind.Null ? null : resolve(DockActions.String(op, key, 40)) },
                _ => throw new ArgumentException("Unsupported canvas item field: " + key)
            };
        }
        if (item.From != null && (item.To == null || item.From == item.To || item.Kind is not (DeskItemKind.Arrow or DeskItemKind.Line)) ||
            item.To != null && item.From == null) throw new ArgumentException("A connector needs two different endpoints and must be a line or arrow.");
        if (item.Kind == DeskItemKind.Chart && DockCanvas.Chart(item.Text).Length == 0) throw new ArgumentException("A chart needs label,value rows.");
        if (item.Kind == DeskItemKind.Frame && item.Frame != null) throw new ArgumentException("Frames cannot be nested inside other frames.");
        return item;
    }

    private static double Number(JsonElement op, string key) => op.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetDouble(out var number) && double.IsFinite(number) && Math.Abs(number) <= 10_000_000 ? number : throw new ArgumentException("Provide a finite canvas " + key + ".");
    private static T Choice<T>(JsonElement op, string key) where T : struct, Enum => Enum.TryParse<T>(DockActions.String(op, key, 40), true, out var choice) &&
        Enum.IsDefined(choice) ? choice : throw new ArgumentException("Choose a supported canvas " + key + ".");
    private static string Color(JsonElement op, string key, bool none)
    {
        var value = DockActions.String(op, key, 7);
        return DockCanvasGeometry.IsColor(value) || none && value == "none" ? value : throw new ArgumentException("Use a hexadecimal canvas color.");
    }
    private static string Describe(DeskBoardItem item) => item.Kind + (item.Text.Length == 0 ? " " + item.Id.ToString()[..8] : " “" + DockDeskspaces.Clip(item.Text.Replace('\n', ' '), 80) + "”");
    private static string Fields(JsonElement op) => string.Join("\n", op.EnumerateObject().Where(p => p.Name is not ("op" or "key" or "kind" or "target" or "targets"))
        .Select(p => p.Name.Replace('_', ' ') + ": " + (p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : p.Value.GetRawText())));
}
