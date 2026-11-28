using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Data.Sqlite;
using Microsoft.Win32;

namespace WindowsDock;

public partial class DashboardWindow
{
    private sealed record ClipboardViewPreferences(string Filter = "All", string RawFormat = "UnicodeText");

    private void ShowClipboardWidget()
    {
        var (window, content, cancellation) = CreateDockPanel("Clipboard", "", 780, 0xE77F, green, widget: true);
        BuildClipboardHub(window, content, cancellation, false); window.Show();
    }
    private void ShowDocumentShelf()
    {
        var (window, content, cancellation) = CreateDockPanel("Document shelf", "", 780, 0xE8B7, accent, widget: true);
        BuildClipboardHub(window, content, cancellation, true); window.Show();
    }
    private void BuildPinnedClipboard(StackPanel content, CancellationToken cancellation) => BuildClipboardHub(this, content, cancellation, false);

    private void BuildClipboardHub(Window owner, StackPanel content, CancellationToken cancellation, bool initialShelf)
    {
        var preferences = DockData.Read<ClipboardViewPreferences>("clipboard-view.json") ?? new();
        var shelfMode = initialShelf;
        var selected = (Guid?)null;
        var refreshVersion = 0; var previewVersion = 0; var previewTab = 0; var previewPending = true;
        Button historyButton = null!, shelfButton = null!, clear = null!;
        var list = new StackPanel(); var details = new StackPanel();
        var status = Text("", 11, AssistantSecondary); status.TextWrapping = TextWrapping.Wrap;
        var statusStyle = new Style(typeof(TextBlock)); var emptyStatus = new DataTrigger { Binding = new Binding("Text") { RelativeSource = RelativeSource.Self }, Value = "" };
        emptyStatus.Setters.Add(new Setter(VisibilityProperty, Visibility.Collapsed)); statusStyle.Triggers.Add(emptyStatus); status.Style = statusStyle;
        var count = Text("", 11, AssistantSecondary);
        var input = Field("Search clipboard and shelf", 190); input.Width = double.NaN;
        input.Tag = "Search clipboard and shelf";
        AutomationProperties.SetName(input, "Search clipboard and document shelf");
        var filter = new ComboBox { ItemsSource = new[] { "All", "Text", "Images", "Files", "Pinned" }, MinWidth = 85, Margin = new Thickness(8, 0, 0, 0) };
        filter.SelectedItem = preferences.Filter; if (filter.SelectedIndex < 0) filter.SelectedIndex = 0;
        AutomationProperties.SetName(filter, "Clipboard filter");
        var navigation = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        historyButton = QuietButton("History", () => SelectShelf(false));
        shelfButton = QuietButton("Document shelf", () => SelectShelf(true));
        historyButton.Margin = new Thickness(0, 0, 18, 0); shelfButton.Margin = new Thickness(0, 0, 18, 0);
        navigation.Children.Add(historyButton); navigation.Children.Add(shelfButton);
        var recording = Switch("Record clipboard history", DockClipboardStore.Preferences.Recording);
        AutomationProperties.SetName(recording, "Record clipboard history");
        recording.Click += (_, _) => { DockClipboardStore.SetRecording(recording.IsChecked == true); status.Text = recording.IsChecked == true ? "History recording resumed." : "Recording paused. Saved items are kept."; };
        navigation.Children.Add(recording); var recordLabel = Text("Record history", 11, AssistantSecondary); recordLabel.Margin = new Thickness(6, 0, 0, 0); recordLabel.VerticalAlignment = VerticalAlignment.Center; navigation.Children.Add(recordLabel); content.Children.Add(navigation);
        var toolbar = new WrapPanel { Margin = new Thickness(18, 0, 0, 0) };
        var capture = ActionButton("Capture current", async () => await Act(async () =>
        {
            var item = await DockClipboardCapture.CaptureAsync();
            if (item == null) { status.Text = "No supported content, or the source excluded this item from history."; return; }
            selected = item.Id; status.Text = "Clipboard captured."; await Refresh(true);
        }));
        toolbar.Children.Add(capture);
        toolbar.Children.Add(ActionButton("Import files…", async () =>
        {
            var picker = new OpenFileDialog { Title = "Add documents to the shelf", Multiselect = true, CheckFileExists = true, Filter = "All files|*.*" };
            modalOpen = true;
            try { if (picker.ShowDialog(owner) == true) await Import(picker.FileNames); }
            finally { modalOpen = false; }
        }));
        clear = QuietButton("Clear history", async () =>
        {
            if (!await ConfirmAsync(owner, "Clear recent history? Pinned and shelf items will stay.", "Clear history")) return;
            await Act(async () => { await Task.Run(DockClipboardStore.ClearHistory, cancellation); selected = null; await Refresh(true); });
        });
        toolbar.Children.Add(clear);
        foreach (FrameworkElement button in toolbar.Children) button.Margin = new Thickness(0, 0, 6, 0);
        navigation.Children.Add(toolbar);
        var search = new DockPanel { Margin = new Thickness(0, 0, 0, 9) }; DockPanel.SetDock(filter, Dock.Right); search.Children.Add(filter); search.Children.Add(input);
        content.Children.Add(search); content.Children.Add(status); content.Children.Add(count);
        var listScroll = new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 250, MinHeight = 100 };
        var detailScroll = new ScrollViewer { Content = details, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 250 };
        var split = new Grid { Margin = new Thickness(0, 7, 0, 0) };
        split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
        split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });
        split.Children.Add(listScroll); Grid.SetColumn(detailScroll, 2); split.Children.Add(detailScroll);
        content.Children.Add(split);
        bool? wide = null;
        split.SizeChanged += (_, _) =>
        {
            var next = split.ActualWidth >= 580; if (wide == next) return; wide = next;
            if (next)
            {
                split.RowDefinitions.Clear(); Grid.SetRow(detailScroll, 0); Grid.SetColumn(detailScroll, 2);
                split.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star); split.ColumnDefinitions[1].Width = new GridLength(12);
                split.ColumnDefinitions[2].Width = new GridLength(1.25, GridUnitType.Star); listScroll.MaxHeight = 250;
            }
            else
            {
                split.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star); split.ColumnDefinitions[1].Width = new GridLength(0); split.ColumnDefinitions[2].Width = new GridLength(0);
                split.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); split.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                Grid.SetRow(detailScroll, 1); Grid.SetColumn(detailScroll, 0); listScroll.MaxHeight = 160;
            }
        };
        FileSystemWatcher? watcher = null;
        content.Loaded += (_, _) =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DockClipboardStore.DatabasePath)!);
            watcher = new FileSystemWatcher(Path.GetDirectoryName(DockClipboardStore.DatabasePath)!, Path.GetFileName(DockClipboardStore.DatabasePath))
                { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName };
            watcher.Changed += Changed; watcher.Created += Changed; watcher.EnableRaisingEvents = content.IsVisible;
        };
        content.Unloaded += (_, _) => { watcher?.Dispose(); watcher = null; };
        content.IsVisibleChanged += (_, _) => { if (watcher != null) watcher.EnableRaisingEvents = content.IsVisible; };
        cancellation.Register(() => { watcher?.Dispose(); watcher = null; });
        void Changed(object sender, FileSystemEventArgs args)
        {
            if (!cancellation.IsCancellationRequested) Dispatcher.BeginInvoke(() => { if (!cancellation.IsCancellationRequested) _ = Refresh(false); });
        }
        input.TextChanged += (_, _) => _ = Refresh(false);
        filter.SelectionChanged += (_, _) => { preferences = preferences with { Filter = filter.SelectedItem?.ToString() ?? "All" }; SavePreferences(); _ = Refresh(false); };
        content.AllowDrop = true;
        content.PreviewDragOver += (_, args) => { if (args.Data.GetDataPresent(DataFormats.FileDrop)) { args.Effects = DragDropEffects.Copy; args.Handled = true; } };
        content.PreviewDrop += async (_, args) => { if (args.Data.GetData(DataFormats.FileDrop) is string[] paths) { args.Handled = true; await Import(paths); } };
        content.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { input.Focus(); input.SelectAll(); args.Handled = true; }
        };
        _ = Initialize();

        async Task Initialize() { await Act(async () => { await Task.Run(DockClipboardStore.MigratePins, cancellation); await Refresh(true); }); }
        void SelectShelf(bool value) { shelfMode = value; selected = null; _ = Refresh(true); }
        void SavePreferences() { try { DockData.Save("clipboard-view.json", preferences); } catch (Exception error) when (ClipboardError(error)) { } }
        async Task Act(Func<Task> action)
        {
            try { await action(); }
            catch (OperationCanceledException) { }
            catch (Exception error) when (ClipboardError(error)) { if (!cancellation.IsCancellationRequested) status.Text = error is ArgumentException or ExternalException ? error.Message : "The clipboard or shelf item could not be read or saved."; }
        }
        async Task Import(string[] paths)
        {
            await Act(async () =>
            {
                var added = 0; var failures = 0;
                foreach (var path in paths.Take(32))
                {
                    cancellation.ThrowIfCancellationRequested();
                    try { var item = await Task.Run(() => DockClipboardStore.Import(path), cancellation); selected = item.Id; added++; }
                    catch (Exception error) when (ClipboardError(error)) { failures++; }
                }
                shelfMode = true; status.Text = $"{added} saved to the shelf." + (failures > 0 ? $" {failures} could not be added. Files must be at most 32 MB." : ""); await Refresh(true);
            });
        }
        async Task Refresh(bool forcePreview)
        {
            previewPending |= forcePreview;
            var version = ++refreshVersion; var query = input.Text; var mode = shelfMode; var kind = filter.SelectedItem?.ToString() ?? "All";
            await Act(async () =>
            {
                await Task.Delay(120, cancellation); if (version != refreshVersion) return;
                var items = await Task.Run(() => DockClipboardStore.List(mode, query), cancellation);
                if (version != refreshVersion || cancellation.IsCancellationRequested) return;
                items = items.Where(item => kind switch { "Text" => item.Kind == "Text", "Images" => item.Kind == "Image", "Files" => item.Kind == "File", "Pinned" => item.Pinned, _ => true }).ToArray();
                historyButton.Foreground = mode ? AssistantSecondary : AssistantInk; shelfButton.Foreground = mode ? AssistantInk : AssistantSecondary;
                historyButton.FontWeight = mode ? FontWeights.Normal : FontWeights.SemiBold; shelfButton.FontWeight = mode ? FontWeights.SemiBold : FontWeights.Normal;
                clear.Visibility = mode ? Visibility.Collapsed : Visibility.Visible;
                count.Text = items.Length + (mode ? " saved items" : " items · latest 100, plus pinned and shelf items");
                list.Children.Clear();
                foreach (var item in items)
                {
                    var line = new DockPanel();
                    var icon = DockGlyph(item.Kind == "Image" ? 0xE91B : item.Kind == "Text" ? 0xE8A5 : 0xE7C3, 17, AssistantSecondary);
                    icon.Margin = new Thickness(0, 2, 10, 0); line.Children.Add(icon);
                    var labels = new StackPanel(); var title = Text(item.Title, 12.5, AssistantInk, true); title.TextTrimming = TextTrimming.CharacterEllipsis; labels.Children.Add(title);
                    labels.Children.Add(Text($"{item.Kind} · {ClipSize(item.Size)} · {item.At.ToLocalTime():t}" + (item.Pinned ? " · Pinned" : "") + (item.Shelved && !mode ? " · Shelf" : ""), 10.5, AssistantSecondary)); line.Children.Add(labels);
                    var open = PlainButton(line, "Preview " + item.Title, () => { selected = item.Id; _ = Preview(item); });
                    open.HorizontalContentAlignment = HorizontalAlignment.Stretch; open.Margin = new Thickness(0, 0, 0, 3); open.Padding = new Thickness(8);
                    if (item.Id == selected) open.Background = controlSelected; list.Children.Add(open);
                    EnableDrag(open, () => item.Files.Length > 0 ? new DataObject(DataFormats.FileDrop, item.Files.Select(file => DockClipboardStore.Materialize(item.Id, file)).ToArray())
                        : item.Text.Length > 0 ? new DataObject(DataFormats.UnicodeText, item.Text) : null);
                }
                if (items.Length == 0) { list.Children.Add(Text(mode ? "Drop documents here or choose Import files." : "Copy something, then return here. Recording continues while the dock is closed.", 12, AssistantSecondary)); details.Children.Clear(); selected = null; return; }
                var chosen = items.FirstOrDefault(item => item.Id == selected);
                if (chosen == null) { chosen = items[0]; selected = chosen.Id; forcePreview = true; }
                if (forcePreview || previewPending) { previewPending = false; await Preview(chosen); }
            });
        }
        async Task Preview(ClipboardEntry item)
        {
            var version = ++previewVersion; details.Children.Clear();
            var heading = Text(item.Title, 15, AssistantInk, true); heading.TextWrapping = TextWrapping.Wrap; details.Children.Add(heading);
            var actions = new WrapPanel { Margin = new Thickness(0, 6, 0, 8) };
            actions.Children.Add(ActionButton("Copy", async () => await Act(async () => { await Task.Run(() => DockClipboardCapture.Restore(item), cancellation); status.Text = "Copied. Paste into any app."; })));
            if (item.Files.Length == 1) actions.Children.Add(ActionButton("Save as…", async () => await SavePayload(item, item.Files[0].Key, item.Files[0].Name)));
            else if (item.Kind == "Text" && item.Formats.FirstOrDefault(value => value.Name == "UnicodeText" || value.Name == "Text") is { } textExport)
                actions.Children.Add(ActionButton("Save text…", async () => await SavePayload(item, textExport.Key, "Clipboard text.txt", true)));
            actions.Children.Add(ActionButton(item.Pinned ? "Unpin" : "Pin", async () => await Act(async () => { await Task.Run(() => DockClipboardStore.Mark(item.Id, pinned: !item.Pinned), cancellation); await Refresh(true); })));
            actions.Children.Add(ActionButton(item.Shelved ? "Remove from shelf" : "Keep on shelf", async () => await Act(async () => { await Task.Run(() => DockClipboardStore.Mark(item.Id, shelf: !item.Shelved), cancellation); status.Text = item.Shelved ? "Removed from the shelf. History is kept." : "Saved to the shelf."; await Refresh(true); })));
            actions.Children.Add(QuietButton("Delete", async () =>
            {
                if (await ConfirmAsync(owner, "Delete this saved item from both history and the shelf?", "Delete item"))
                    await Act(async () => { await Task.Run(() => DockClipboardStore.Remove(item.Id), cancellation); selected = null; await Refresh(true); });
            }));
            foreach (FrameworkElement action in actions.Children) action.Margin = new Thickness(0, 0, 5, 4);
            details.Children.Add(actions);
            if (item.Shelved)
            {
                var edit = new StackPanel { Visibility = Visibility.Collapsed };
                var editButton = QuietButton("Edit details", () => edit.Visibility = edit.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible);
                editButton.Margin = new Thickness(6, 0, 0, 4);
                actions.Children.Add(editButton);
                var rename = Field("Shelf title", 170); rename.Width = double.NaN; rename.Text = item.Title;
                var tags = Field("Tags", 170); tags.Width = double.NaN; tags.Text = item.Tags;
                AutomationProperties.SetName(rename, "Shelf item title"); AutomationProperties.SetName(tags, "Shelf item tags");
                edit.Children.Add(Text("Name", 11, AssistantSecondary)); edit.Children.Add(rename); edit.Children.Add(Text("Tags", 11, AssistantSecondary)); edit.Children.Add(tags);
                edit.Children.Add(QuietButton("Save name and tags", async () => await Act(async () => { var title = rename.Text; var labels = tags.Text; await Task.Run(() => DockClipboardStore.Rename(item.Id, title, labels), cancellation); await Refresh(true); })));
                details.Children.Add(edit);
            }
            var tabs = new WrapPanel { Margin = new Thickness(0, 8, 0, 8) };
            tabs.Children.Add(QuietButton("Preview", () => { previewTab = 0; _ = Preview(item); }));
            tabs.Children.Add(QuietButton("Raw formats (" + item.Formats.Length + ")", () => { previewTab = 1; _ = Preview(item); }));
            foreach (FrameworkElement tab in tabs.Children) tab.Margin = new Thickness(0, 0, 14, 0);
            details.Children.Add(tabs);
            var body = new StackPanel(); details.Children.Add(body);
            if (previewTab == 1)
            {
                if (item.Formats.Length == 0) { body.Children.Add(Text("Imported file. Its original bytes are available from Preview.", 11, AssistantSecondary)); return; }
                var format = new ComboBox { ItemsSource = item.Formats.Select(value => value.Name).ToArray(), HorizontalAlignment = HorizontalAlignment.Stretch };
                AutomationProperties.SetName(format, "Raw clipboard format");
                format.SelectedIndex = Math.Max(0, Array.FindIndex(item.Formats, value => value.Name == preferences.RawFormat));
                var raw = ReadonlyClipText(""); var info = Text("", 11, AssistantSecondary); info.TextWrapping = TextWrapping.Wrap;
                var save = ActionButton("Save raw data…");
                format.SelectionChanged += (_, _) => { preferences = preferences with { RawFormat = format.SelectedItem?.ToString() ?? preferences.RawFormat }; SavePreferences(); _ = ShowRaw(); }; save.Click += async (_, _) =>
                {
                    var representation = item.Formats[format.SelectedIndex];
                    await SavePayload(item, representation.Key, "Clipboard " + representation.Name + DockClipboardCapture.RawExtension(representation.Name));
                };
                body.Children.Add(format); body.Children.Add(info); body.Children.Add(raw); body.Children.Add(save); await ShowRaw(); return;
                async Task ShowRaw()
                {
                    var index = format.SelectedIndex; if (index < 0) return; var representation = item.Formats[index];
                    save.IsEnabled = representation.Size > 0;
                    info.Text = ClipSize(representation.Size) + (representation.Notice is { } note ? " · " + note : "") + (representation.Size > 128_000 ? " · preview is shortened; export preserves all bytes" : "");
                    if (representation.Size == 0) { raw.Text = representation.Notice ?? "This format has no retained byte representation."; return; }
                    await Act(async () => { var bytes = await Task.Run(() => DockClipboardStore.ReadPayload(item.Id, representation.Key), cancellation); var text = DockClipboardCapture.RawPreview(representation.Name, bytes); if (version == previewVersion && index == format.SelectedIndex) raw.Text = text; });
                }
            }
            if (item.Files.Length > 0)
            {
                foreach (var file in item.Files)
                {
                    var row = new StackPanel { Margin = new Thickness(0, 0, 0, 8) }; row.Children.Add(Text(file.Name + " · " + ClipSize(file.Size), 12, AssistantInk, true));
                    var buttons = new WrapPanel();
                    buttons.Children.Add(ActionButton("Save as…", async () => await SavePayload(item, file.Key, file.Name)));
                    buttons.Children.Add(QuietButton("Open", async () => await Act(async () => { var path = await Task.Run(() => DockClipboardStore.Materialize(item.Id, file), cancellation); OpenTarget(path); })));
                    row.Children.Add(buttons); body.Children.Add(row);
                }
                var first = item.Files[0];
                await Act(async () =>
                {
                    var bytes = await Task.Run(() => DockClipboardStore.ReadPayload(item.Id, first.Key), cancellation);
                    if (version != previewVersion || cancellation.IsCancellationRequested) return;
                    if (first.MediaType.StartsWith("image/", StringComparison.Ordinal))
                    {
                        var image = new BitmapImage(); using var stream = new MemoryStream(bytes); image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.DecodePixelWidth = 600; image.StreamSource = stream; image.EndInit(); image.Freeze();
                        body.Children.Insert(0, new Image { Source = image, Stretch = Stretch.Uniform, MaxHeight = 150, HorizontalAlignment = HorizontalAlignment.Left });
                    }
                    else if (first.MediaType == "application/pdf" || first.MediaType == "text/plain" || Path.GetExtension(first.Name).Equals(".docx", StringComparison.OrdinalIgnoreCase))
                    {
                        var text = await Task.Run(() => IndexedDocumentText.Read(first.Name, bytes, cancellation), cancellation);
                        if (version == previewVersion) body.Children.Add(ReadonlyClipText(text.Length == 0 ? "No text preview is available. Open or save the original file." : text[..Math.Min(text.Length, 64_000)]));
                    }
                });
            }
            if (item.Text.Length > 0)
            {
                body.Children.Add(ReadonlyClipText(item.Text));
                var textFormat = item.Formats.FirstOrDefault(value => value.Name == "UnicodeText") ?? item.Formats.FirstOrDefault(value => value.Name == "Text");
                if (textFormat != null) body.Children.Add(ActionButton("Save text…", async () => await SavePayload(item, textFormat.Key, "Clipboard text.txt", true)));
            }
            if (item.Files.Length == 0 && item.Text.Length == 0) body.Children.Add(Text("Use Raw formats to inspect and save this content.", 12, AssistantSecondary));
        }
        async Task SavePayload(ClipboardEntry item, string key, string name, bool asText = false)
        {
            var picker = new SaveFileDialog { FileName = DockClipboardStore.SafeName(name), Filter = "All files|*.*", AddExtension = true, OverwritePrompt = true };
            modalOpen = true;
            try
            {
                if (picker.ShowDialog(owner) == true)
                {
                    var destination = picker.FileName;
                    await Act(async () => { await Task.Run(() => { if (asText) DockClipboardStore.ExportText(item.Id, item.Formats.First(format => format.Key == key), destination); else DockClipboardStore.Export(item.Id, key, destination); }, cancellation); status.Text = "Saved " + Path.GetFileName(destination) + "."; });
                }
            }
            finally { modalOpen = false; }
        }
    }

    private TextBox ReadonlyClipText(string text)
    {
        var box = Field("Clipboard content", 150); box.Width = double.NaN; box.Text = text; box.IsReadOnly = true; box.AcceptsReturn = true;
        box.TextWrapping = TextWrapping.Wrap; box.FontFamily = new FontFamily("Cascadia Mono, Consolas"); box.FontSize = 11;
        box.VerticalScrollBarVisibility = ScrollBarVisibility.Auto; box.MaxHeight = 220; box.MinHeight = 75; box.Margin = new Thickness(0, 6, 0, 7);
        return box;
    }
    private static string ClipSize(long value) => value >= 1024 * 1024 ? $"{value / (1024d * 1024):0.#} MB" : value >= 1024 ? $"{value / 1024d:0.#} KB" : value + " bytes";
    private static bool ClipboardError(Exception error) => error is IOException or UnauthorizedAccessException or ExternalException or CryptographicException or SqliteException or JsonException or ArgumentException or InvalidOperationException or NotSupportedException or FormatException;
    private static void EnableDrag(UIElement element, Func<DataObject?> data)
    {
        Point start = default; element.PreviewMouseLeftButtonDown += (_, args) => start = args.GetPosition(element);
        element.PreviewMouseMove += (_, args) =>
        {
            if (args.LeftButton != MouseButtonState.Pressed || !element.IsMouseCaptured) return;
            var moved = args.GetPosition(element) - start;
            if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            try { if (data() is { } item) { args.Handled = true; DragDrop.DoDragDrop(element, item, DragDropEffects.Copy); } }
            catch (Exception error) when (ClipboardError(error)) { }
        };
    }
    private static string ShortLabel(string value)
    {
        var line = string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)); return line.Length > 48 ? line[..47] + "…" : line;
    }
}
