using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.Windows.Shapes.Path;

namespace WindowsDock;

public partial class DashboardWindow
{
    private static readonly (DeskItemKind Kind, string Title)[] CanvasTools =
    [
        (DeskItemKind.Sticky, "Sticky note"), (DeskItemKind.Text, "Text box"), (DeskItemKind.Rectangle, "Rectangle"),
        (DeskItemKind.Ellipse, "Ellipse"), (DeskItemKind.Diamond, "Diamond"), (DeskItemKind.Line, "Line"),
        (DeskItemKind.Arrow, "Arrow"), (DeskItemKind.Sticker, "Sticker"), (DeskItemKind.Image, "Picture"),
        (DeskItemKind.Chart, "Chart"), (DeskItemKind.Table, "Table"), (DeskItemKind.Frame, "Frame")
    ];
    private static readonly string[] CanvasColors = ["#F3F0E7", "#E7BF68", "#DE8A8A", "#C9A3DA", "#8BB5DA", "#8BC6B1", "#A9BE83", "#93989F"];

    private static bool CanvasInputHandlesEscape(object source)
    {
        for (var node = source as DependencyObject; node != null; node = node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node))
        {
            if (node is FrameworkElement element && AutomationProperties.GetAutomationId(element) == "CanvasAgentChat") return true;
            if (node is TextBox box && AutomationProperties.GetName(box) is "Edit canvas text" or "Search this canvas") return true;
        }
        return false;
    }

    private void ShowProjectCanvas(Guid? desk, Guid boardId, bool fromLibrary = false)
    {
        var board = DockDeskspaces.FindCanvas(desk, boardId);
        if (board == null && DockDeskspaces.LocateCanvas(boardId) is { } relocated)
        {
            desk = relocated.SpaceId;
            board = relocated.Canvas;
        }
        if (board == null)
            return;
        var library = fromLibrary || desk == null;
        Action back = library ? ShowProjectCanvases : () => ShowDeskspaces(desk);
        var layout = new DockPanel();
        var (window, _, panelCancellation) = CreateDockPanel(board.Name, "Project canvas", 1120, 0xE7C3, accent,
            backAction: back, backLabel: library ? "Back to canvases" : "Back to deskspace", body: layout, height: 665, expandable: true);
        var viewport = new Grid { ClipToBounds = true, Background = assistantInset, Focusable = true };
        AutomationProperties.SetName(viewport, "Project canvas drawing surface");
        var drawing = new Canvas { Background = Brushes.Transparent };
        var scale = new ScaleTransform(1, 1);
        var pan = new TranslateTransform(28, 28);
        drawing.RenderTransform = new TransformGroup { Children = { scale, pan } };
        viewport.Children.Add(drawing);
        var sidebar = new StackPanel();
        var side = new DockPanel { Width = 262, Margin = new Thickness(12, 0, 0, 0) };
        var finder = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        var find = Field("Search this canvas", 120);
        find.Tag = "Find text or a shape · Ctrl+F";
        finder.Children.Add(find);
        var matches = new StackPanel();
        finder.Children.Add(new ScrollViewer { Content = matches, MaxHeight = 160, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden });
        DockPanel.SetDock(finder, Dock.Top);
        side.Children.Add(finder);
        side.Children.Add(new ScrollViewer { Content = sidebar, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden });
        var status = Text("", 11, AssistantSecondary);
        status.TextWrapping = TextWrapping.Wrap;
        var selection = new HashSet<Guid>();
        var images = new Dictionary<string, BitmapSource?>(StringComparer.Ordinal);
        var items = new Dictionary<Guid, Border>();
        var links = new List<(DeskBoardItem Item, Path Line, Path Hit, Polygon End, Polygon Start)>();
        var ends = new Dictionary<Guid, (Point Start, Point End)>();
        var adornments = new List<FrameworkElement>();
        var lastRoute = DeskRoute.Straight;
        string? openPicker = null;
        Guid? selected = null;
        Guid? connectFrom = null;
        var drawingInk = false;
        var handTool = false;
        var spacePan = false;
        TextBox? inlineEditor = null;
        Guid? inlineId = null;
        var deleteArmed = false;
        Polyline? ink = null;
        Point? panStart = null;
        Point originalPan = default;
        Rectangle? marquee = null;
        Point marqueeStart = default;
        var minimap = new Canvas { Width = 150, Height = 90, Background = assistantInset, ClipToBounds = true };
        Rect mapBounds = Rect.Empty;
        var canvasClosed = false;
        var pendingBoardRefresh = false;
        var drawnRevision = "";
        var refreshBoard = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
        FileSystemWatcher? boardWatch = null;

        var dots = new DrawingBrush(new GeometryDrawing(Brush("#2EFFFFFF"), null, new EllipseGeometry(new Point(1, 1), 1, 1)))
        {
            TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 24, 24), ViewportUnits = BrushMappingMode.Absolute,
            Viewbox = new Rect(0, 0, 24, 24), ViewboxUnits = BrushMappingMode.Absolute, Transform = drawing.RenderTransform
        };
        var grid = new Border { Background = SystemParameters.HighContrast ? null : dots, IsHitTestVisible = false };
        viewport.Children.Insert(0, grid);

        // Tools sit in a floating rail on the left of the board. A click drops that item in the middle of the view;
        // the pen and connector stay on until used or until Esc.
        var rail = new StackPanel { Margin = new Thickness(6) };
        var railCard = Floating(rail, HorizontalAlignment.Left, VerticalAlignment.Top);
        railCard.Margin = new Thickness(12, 12, 0, 12);
        Button? penButton = null, connectButton = null, handButton = null;
        void AddTool(FrameworkElement icon, string label, Action action, out Button button)
        {
            button = MakeButton(icon, label, action);
            button.Style = (Style)FindResource("AssistantPickerButton");
            button.Width = button.Height = 34;
            button.Padding = new Thickness(0);
            button.Margin = new Thickness(0, 0, 0, 2);
            button.HorizontalContentAlignment = HorizontalAlignment.Center;
            button.ToolTip = label;
            rail.Children.Add(button);
        }
        void Separator() => rail.Children.Add(new Border { Height = 1, Margin = new Thickness(6, 4, 6, 6), Background = AssistantRule });
        AddTool(DockGlyph(0xE7C9, 18, AssistantInk), "Hand tool (H). Hold Space or middle-drag to pan", () =>
        {
            handTool = !handTool;
            drawingInk = false;
            connectFrom = null;
            MarkTools();
        }, out var hand);
        handButton = hand;
        AddTool(CanvasToolIcon("pen"), "Pen (draw freehand)", () =>
        {
            drawingInk = !drawingInk;
            handTool = false;
            connectFrom = null;
            status.Text = drawingInk ? "Drawing. Press Esc or click the pen again to stop." : "";
            MarkTools();
        }, out var pen);
        penButton = pen;
        AddTool(CanvasToolIcon("connect"), "Connect two items with an arrow", () =>
        {
            drawingInk = false;
            handTool = false;
            connectFrom = selected is { } id && items.ContainsKey(id) ? id : null;
            status.Text = connectFrom == null ? "Select a starting item first." : "Now select the item the arrow points to.";
            MarkTools();
        }, out var connect);
        connectButton = connect;
        Separator();
        foreach (var (kind, title) in CanvasTools)
        {
            var toolKind = kind;
            AddTool(CanvasToolIcon(kind.ToString()), "Add " + title.ToLowerInvariant(), () => Run(() =>
            {
                drawingInk = false;
                handTool = false;
                connectFrom = null;
                MarkTools();
                if (toolKind == DeskItemKind.Image)
                {
                    if (DockDeskImages.Choose(DialogOwner(window)) is { } image)
                        Insert(toolKind, image: image);
                }
                else
                    Insert(toolKind);
            }), out _);
        }
        var railScroll = new ScrollViewer { Content = rail, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden };
        railCard.Child = railScroll;
        viewport.Children.Add(railCard);

        var zoomLabel = Text("100%", 12, AssistantSecondary);
        zoomLabel.Width = 42;
        zoomLabel.TextAlignment = TextAlignment.Center;
        zoomLabel.VerticalAlignment = VerticalAlignment.Center;
        var zoomRow = new StackPanel { Orientation = Orientation.Horizontal };
        zoomRow.Children.Add(ChipIcon(0xE738, "Zoom out", () => ZoomBy(1 / 1.25)));
        zoomRow.Children.Add(zoomLabel);
        zoomRow.Children.Add(ChipIcon(0xE710, "Zoom in", () => ZoomBy(1.25)));
        zoomRow.Children.Add(ChipIcon(0xE9A6, "Fit the board in view", Fit));
        var zoomCard = Floating(zoomRow, HorizontalAlignment.Right, VerticalAlignment.Bottom);
        zoomCard.Margin = new Thickness(0, 0, 12, 12);
        viewport.Children.Add(zoomCard);

        var editRow = new StackPanel { Orientation = Orientation.Horizontal };
        editRow.Children.Add(ChipIcon(0xE7A7, "Undo (Ctrl+Z)", Undo));
        editRow.Children.Add(ChipIcon(0xE7A6, "Redo (Ctrl+Y)", Redo));
        editRow.Children.Add(ChipIcon(0xE8B3, "Select all canvas items", () =>
        {
            selection.Clear();
            selection.UnionWith(board.Items.Select(item => item.Id));
            selected = selection.Count == 0 ? null : selection.First();
            Draw(); Inspect();
        }));
        editRow.Children.Add(ChipIcon(0xE77F, "Paste a picture, text or table cells (Ctrl+V)", () => Run(Paste)));
        editRow.Children.Add(ChipIcon(0xE721, "Search this canvas (Ctrl+F)", () => { find.Focus(); find.SelectAll(); }));
        editRow.Children.Add(ChipIcon(0xE713, "Canvas name and settings", () => Select(null)));
        editRow.Children.Add(ChipIcon(0xE74E, "Export and recover canvas", () => ShowCanvasFiles(desk, boardId)));
        editRow.Children.Add(ChipIcon(0xEAB7, "Create agent task from selection", () => ShowCanvasTask(desk, boardId, selection.ToArray())));
        var editCard = Floating(editRow, HorizontalAlignment.Right, VerticalAlignment.Top);
        editCard.Margin = new Thickness(0, 12, 12, 0);
        viewport.Children.Add(editCard);
        var mapCard = Floating(minimap, HorizontalAlignment.Left, VerticalAlignment.Bottom);
        mapCard.Margin = new Thickness(76, 0, 0, 12);
        viewport.Children.Add(mapCard);
        var overlays = new FrameworkElement[] { railCard, zoomCard, editCard, mapCard };
        minimap.MouseLeftButtonDown += (_, args) =>
        {
            if (mapBounds.IsEmpty)
                return;
            var point = args.GetPosition(minimap);
            var factor = Math.Min(150 / mapBounds.Width, 90 / mapBounds.Height);
            var target = new Point(mapBounds.Left + point.X / factor, mapBounds.Top + point.Y / factor);
            pan.X = viewport.ActualWidth / 2 - target.X * scale.ScaleX;
            pan.Y = viewport.ActualHeight / 2 - target.Y * scale.ScaleY;
            args.Handled = true;
        };
        scale.Changed += (_, _) => DrawMinimap();
        pan.Changed += (_, _) => DrawMinimap();

        var right = new DockPanel { Width = 420, Margin = new Thickness(12, 0, 0, 0) };
        side.Width = double.NaN; side.Margin = new Thickness(0);
        var rightBody = new Grid();
        rightBody.Children.Add(side);
        var agentChat = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch };
        AutomationProperties.SetAutomationId(agentChat, "CanvasAgentChat");
        rightBody.Children.Add(agentChat);
        var chatMode = DockData.Read<Dictionary<Guid, bool>>("canvas-chat-visible.json")?.GetValueOrDefault(boardId, true) ?? true;
        var mode = Segmented("Canvas sidebar", ["Agents", "Properties"], chatMode ? 0 : 1, index => SetMode(index == 0));
        mode.Margin = new Thickness(0, 0, 0, 10);
        DockPanel.SetDock(mode, Dock.Top); right.Children.Add(mode); right.Children.Add(rightBody);
        DockPanel.SetDock(right, Dock.Right); layout.Children.Add(right);
        layout.Children.Add(viewport);
        SetMode(chatMode);
        scale.Changed += (_, _) => zoomLabel.Text = $"{scale.ScaleX * 100:0}%";

        void SetMode(bool agents)
        {
            if (agents && agentChat.Content == null)
                agentChat.Content = BuildCanvasChat(window, boardId, () => selection.ToArray(), QueueBoardRefresh, panelCancellation);
            side.Visibility = agents ? Visibility.Collapsed : Visibility.Visible;
            agentChat.Visibility = agents ? Visibility.Visible : Visibility.Collapsed;
            right.Width = agents ? 420 : 262;
            try { DockData.Update<Dictionary<Guid, bool>>("canvas-chat-visible.json", saved =>
                { saved ??= []; saved[boardId] = agents; return saved; }); }
            catch (Exception error) when (DockActions.IsActionError(error)) { status.Text = error.Message; }
        }

        void MarkTools()
        {
            foreach (var (button, on) in new[] { (penButton, drawingInk), (connectButton, connectFrom != null), (handButton, handTool) })
                if (button != null)
                {
                    button.Background = on ? controlSelected : Brushes.Transparent;
                    AutomationProperties.SetItemStatus(button, on ? "On" : "");
                }
            viewport.Cursor = handTool || spacePan ? Cursors.Hand : drawingInk ? Cursors.Pen : null;
        }

        void ZoomBy(double factor)
        {
            var center = new Point(viewport.ActualWidth / 2, viewport.ActualHeight / 2);
            var next = Math.Clamp(scale.ScaleX * factor, .15, 3);
            var ratio = next / scale.ScaleX;
            pan.X = center.X - (center.X - pan.X) * ratio;
            pan.Y = center.Y - (center.Y - pan.Y) * ratio;
            scale.ScaleX = scale.ScaleY = next;
        }

        bool OnOverlay(object source)
        {
            for (var element = source as DependencyObject; element != null; element = VisualTreeHelper.GetParent(element))
                if (overlays.Contains(element))
                    return true;
            return false;
        }
        viewport.PreviewMouseWheel += (_, args) =>
        {
            if (OnOverlay(args.OriginalSource)) return;
            var point = args.GetPosition(viewport);
            var next = Math.Clamp(scale.ScaleX * (args.Delta > 0 ? 1.15 : 1 / 1.15), .15, 3);
            var ratio = next / scale.ScaleX;
            pan.X = point.X - (point.X - pan.X) * ratio;
            pan.Y = point.Y - (point.Y - pan.Y) * ratio;
            scale.ScaleX = scale.ScaleY = next;
            args.Handled = true;
        };
        viewport.PreviewMouseRightButtonDown += (_, args) =>
        {
            if (OnOverlay(args.OriginalSource)) return;
            panStart = args.GetPosition(viewport);
            originalPan = new Point(pan.X, pan.Y);
            viewport.CaptureMouse();
            args.Handled = true;
        };
        viewport.PreviewMouseRightButtonUp += (_, args) =>
        {
            if (panStart == null) return;
            panStart = null;
            viewport.ReleaseMouseCapture();
            args.Handled = true;
        };
        viewport.PreviewMouseDown += (_, args) =>
        {
            if (args.ChangedButton != MouseButton.Middle || OnOverlay(args.OriginalSource)) return;
            panStart = args.GetPosition(viewport);
            originalPan = new Point(pan.X, pan.Y);
            viewport.CaptureMouse();
            args.Handled = true;
        };
        viewport.PreviewMouseUp += (_, args) =>
        {
            if (args.ChangedButton != MouseButton.Middle || panStart == null) return;
            panStart = null;
            viewport.ReleaseMouseCapture();
            args.Handled = true;
        };
        viewport.PreviewMouseLeftButtonDown += (_, args) =>
        {
            if (OnOverlay(args.OriginalSource))
                return;
            if (handTool || spacePan)
            {
                panStart = args.GetPosition(viewport);
                originalPan = new Point(pan.X, pan.Y);
                viewport.CaptureMouse();
                args.Handled = true;
                return;
            }
            var point = args.GetPosition(drawing);
            if (!drawingInk)
            {
                if (!ReferenceEquals(args.OriginalSource, drawing) && !ReferenceEquals(args.OriginalSource, viewport))
                    return;
                marqueeStart = point;
                marquee = new Rectangle { Stroke = AccentFill, Fill = new SolidColorBrush(Color.FromArgb(25, 220, 185, 100)),
                    StrokeThickness = 1 / scale.ScaleX, IsHitTestVisible = false };
                drawing.Children.Add(marquee);
                viewport.CaptureMouse();
                args.Handled = true;
                return;
            }
            ink = new Polyline { Stroke = AssistantInk, StrokeThickness = 3, IsHitTestVisible = false, Points = new PointCollection([point]) };
            drawing.Children.Add(ink);
            viewport.CaptureMouse();
            args.Handled = true;
        };
        viewport.MouseMove += (_, args) =>
        {
            if (panStart is { } origin)
            {
                var delta = args.GetPosition(viewport) - origin;
                pan.X = originalPan.X + delta.X;
                pan.Y = originalPan.Y + delta.Y;
            }
            else if (marquee != null)
            {
                var bounds = new Rect(marqueeStart, args.GetPosition(drawing));
                Canvas.SetLeft(marquee, bounds.Left);
                Canvas.SetTop(marquee, bounds.Top);
                marquee.Width = bounds.Width;
                marquee.Height = bounds.Height;
            }
            else if (ink is { } line && line.Points.Count < 3600)
            {
                var point = args.GetPosition(drawing);
                if ((point - line.Points[^1]).Length > 2)
                    line.Points.Add(point);
            }
        };
        viewport.PreviewMouseLeftButtonUp += (_, args) =>
        {
            if (panStart != null)
            {
                panStart = null;
                viewport.ReleaseMouseCapture();
                args.Handled = true;
                return;
            }
            if (marquee is { } box)
            {
                var bounds = new Rect(marqueeStart, args.GetPosition(drawing));
                drawing.Children.Remove(box);
                marquee = null;
                viewport.ReleaseMouseCapture();
                if (!Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
                    selection.Clear();
                selection.UnionWith(board.Items.Where(item => item.From == null &&
                    bounds.IntersectsWith(DockCanvasEditing.Bounds(item))).Select(item => item.Id));
                selection.UnionWith(DockCanvasEditing.Selection(board, selection));
                selected = selection.Count == 0 ? null : selection.First();
                Draw();
                Inspect();
                args.Handled = true;
                return;
            }
            if (ink is not { } line)
                return;
            var points = line.Points.ToArray();
            ink = null;
            drawing.Children.Remove(line);
            viewport.ReleaseMouseCapture();
            args.Handled = true;
            if (points.Length < 2)
                return;
            var left = points.Min(point => point.X) - 4;
            var top = points.Min(point => point.Y) - 4;
            var width = points.Max(point => point.X) - left + 4;
            var height = points.Max(point => point.Y) - top + 4;
            var item = DockCanvas.Create(DeskItemKind.Ink, left, top) with { Width = width, Height = height,
                Vertices = points.Select(point => new DeskVertex((point.X - left) / width, (point.Y - top) / height)).ToArray() };
            Run(() => Commit(current => current with { Items = [.. current.Items, item] }, item.Id));
        };
        viewport.LostMouseCapture += (_, args) =>
        {
            if (!ReferenceEquals(args.OriginalSource, viewport))
                return;
            panStart = null;
            if (marquee != null)
            {
                drawing.Children.Remove(marquee);
                marquee = null;
            }
            if (ink is { } old)
            {
                ink = null;
                drawing.Children.Remove(old);
            }
        };
        window.PreviewKeyDown += (_, args) =>
        {
            if (Keyboard.FocusedElement is TextBoxBase || right.IsKeyboardFocusWithin)
                return;
            if (args.Key == Key.Space && Keyboard.Modifiers == ModifierKeys.None)
            { spacePan = true; MarkTools(); }
            else if (Keyboard.Modifiers == ModifierKeys.Control && args.Key == Key.F)
            { find.Focus(); find.SelectAll(); }
            else if (Keyboard.Modifiers == ModifierKeys.Control && args.Key is Key.C or Key.X)
                Run(() => CopySelection(args.Key == Key.X));
            else if (Keyboard.Modifiers == ModifierKeys.Control && args.Key == Key.V)
                Run(Paste);
            else if (Keyboard.Modifiers == ModifierKeys.Control && args.Key == Key.Z)
                Undo();
            else if (Keyboard.Modifiers == ModifierKeys.Control && args.Key == Key.Y ||
                Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && args.Key == Key.Z)
                Redo();
            else if (Keyboard.Modifiers == ModifierKeys.Control && args.Key == Key.A)
            {
                selection.UnionWith(board.Items.Select(item => item.Id));
                selected = selection.Count == 0 ? null : selection.First();
                Draw(); Inspect();
            }
            else if (Keyboard.Modifiers == ModifierKeys.Control && args.Key == Key.D)
                DuplicateSelection();
            else if (Keyboard.Modifiers == ModifierKeys.Control && args.Key == Key.G)
                Run(() => Commit(current => DockCanvasEditing.Group(current, selection), selected));
            else if (args.Key == Key.Delete && selection.Count > 0)
                Run(() => Commit(current => DockCanvasEditing.Delete(current, selection), null));
            else if (args.Key == Key.F2 && selected != null)
                BeginTextEdit(selected.Value);
            else if (args.Key == Key.Tab && selection.Count == 1 && Keyboard.Modifiers == ModifierKeys.None)
                AddBranch(false);
            else if (args.Key == Key.Enter && selection.Count == 1 && Keyboard.Modifiers == ModifierKeys.None)
                AddBranch(true);
            else if (args.Key is Key.Left or Key.Right or Key.Up or Key.Down && selection.Count > 0 &&
                Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift)
            {
                var step = Keyboard.Modifiers == ModifierKeys.Shift ? 10 : 1;
                Run(() => Commit(current => DockCanvasEditing.Move(current, selection,
                    args.Key == Key.Left ? -step : args.Key == Key.Right ? step : 0,
                    args.Key == Key.Up ? -step : args.Key == Key.Down ? step : 0), selected));
            }
            else if (Keyboard.Modifiers == ModifierKeys.None && args.Key == Key.H)
            { handTool = !handTool; drawingInk = false; connectFrom = null; MarkTools(); }
            else if (Keyboard.Modifiers == ModifierKeys.None && args.Key == Key.V)
            { handTool = drawingInk = false; connectFrom = null; MarkTools(); }
            else if (Keyboard.Modifiers == ModifierKeys.None && args.Key is Key.N or Key.T)
            {
                handTool = drawingInk = false; connectFrom = null; MarkTools();
                Run(() => Insert(args.Key == Key.N ? DeskItemKind.Sticky : DeskItemKind.Text));
                if (selected is { } added) BeginTextEdit(added);
            }
            else if (args.Key == Key.Escape && (connectFrom != null || drawingInk))
            {
                connectFrom = null;
                drawingInk = false;
                status.Text = "";
                MarkTools();
            }
            else
                return;
            args.Handled = true;
        };
        window.PreviewKeyUp += (_, args) =>
        {
            if (args.Key != Key.Space || !spacePan) return;
            spacePan = false;
            MarkTools();
            args.Handled = true;
        };
        window.Deactivated += (_, _) => { spacePan = false; MarkTools(); };
        window.Closing += (_, _) => FinishTextEdit(true);
        window.LostMouseCapture += (_, _) => { if (pendingBoardRefresh) QueueBoardRefresh(); };
        window.IsVisibleChanged += (_, _) =>
        {
            if (canvasClosed) return;
            if (boardWatch != null) boardWatch.EnableRaisingEvents = window.IsVisible;
            if (window.IsVisible) QueueBoardRefresh(); else refreshBoard.Stop();
        };
        window.Closed += (_, _) => { canvasClosed = true; refreshBoard.Stop(); boardWatch?.Dispose(); };
        refreshBoard.Tick += (_, _) =>
        {
            refreshBoard.Stop();
            if (canvasClosed || !window.IsVisible || inlineEditor != null || side.IsKeyboardFocusWithin || Mouse.Captured != null) return;
            Run(() =>
            {
                var latest = DockDeskspaces.LocateCanvas(boardId);
                if (latest == null) { status.Text = "This canvas was removed in another view."; return; }
                pendingBoardRefresh = false;
                if (DockCanvasAgent.Revision(latest.Canvas) == drawnRevision) return;
                desk = latest.SpaceId;
                board = latest.Canvas;
                selection.RemoveWhere(id => !board.Items.Any(item => item.Id == id));
                if (selected is { } old && !selection.Contains(old)) selected = selection.Count == 0 ? null : selection.First();
                window.Title = board.Name;
                Draw(); Inspect();
                status.Text = "Canvas updated from another editor. Undo is available.";
            });
        };
        side.LostKeyboardFocus += (_, _) => { if (pendingBoardRefresh) QueueBoardRefresh(); };
        try
        {
            boardWatch = new FileSystemWatcher(System.IO.Path.GetDirectoryName(DockData.FilePath("deskspaces.json"))!, "deskspaces.json")
            { NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size };
            boardWatch.Changed += (_, _) => Dispatcher.BeginInvoke(QueueBoardRefresh);
            boardWatch.Created += (_, _) => Dispatcher.BeginInvoke(QueueBoardRefresh);
            boardWatch.Renamed += (_, _) => Dispatcher.BeginInvoke(QueueBoardRefresh);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { status.Text = "Reopen this canvas to see changes made elsewhere."; }
        find.TextChanged += (_, _) => FindItems();
        find.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape) { find.Clear(); viewport.Focus(); args.Handled = true; }
            else if (args.Key == Key.Enter && DockCanvasInteraction.Search(board, find.Text).FirstOrDefault() is { } found)
            { GoTo(found); args.Handled = true; }
        };
        window.Loaded += (_, _) => Fit();
        Draw();
        Inspect();
        window.Show();

        void QueueBoardRefresh()
        {
            if (canvasClosed) return;
            pendingBoardRefresh = true;
            if (!window.IsVisible) return;
            refreshBoard.Stop(); refreshBoard.Start();
        }

        void Paste()
        {
            if (System.Windows.Clipboard.GetData(DockCanvasInteraction.ClipboardFormat) is string copied)
            {
                Guid[] pasted = [];
                Commit(current =>
                {
                    var result = DockCanvasInteraction.Paste(current, copied, ViewCenter());
                    pasted = result.Selected;
                    return result.Board;
                }, null);
                selection.Clear(); selection.UnionWith(pasted);
                selected = pasted[0];
                Draw(); Inspect();
                status.Text = Plural(pasted.Length, "item pasted", "items pasted");
                return;
            }
            if (System.Windows.Clipboard.GetImage() is { } image)
            {
                Insert(DeskItemKind.Image, image: DockDeskImages.Keep(image));
                return;
            }
            if (!System.Windows.Clipboard.ContainsText())
                throw new ArgumentException("Copy a picture, text, or cells from a table first.");
            var text = System.Windows.Clipboard.GetText();
            Insert(text.Contains('\t') ? DeskItemKind.Table : DeskItemKind.Text, text);
        }

        Point ViewCenter() => new((viewport.ActualWidth / 2 - pan.X) / scale.ScaleX, (viewport.ActualHeight / 2 - pan.Y) / scale.ScaleY);

        void CopySelection(bool cut)
        {
            FinishTextEdit(true);
            if (inlineEditor != null) throw new InvalidOperationException("Finish or cancel the current text edit first.");
            if (cut && board.Items.Any(item => DockCanvasEditing.Selection(board, selection).Contains(item.Id) && DockCanvasEditing.IsLocked(board, item)))
                throw new ArgumentException("Unlock the selected items before cutting them.");
            var json = DockCanvasInteraction.Copy(board, selection);
            var data = new System.Windows.DataObject();
            data.SetData(DockCanvasInteraction.ClipboardFormat, json);
            data.SetText(string.Join("\n\n", board.Items.Where(item => selection.Contains(item.Id) && item.From == null)
                .Select(item => item.Text.Length == 0 ? CanvasTitle(item.Kind) : item.Text)));
            System.Windows.Clipboard.SetDataObject(data, true);
            if (cut) Commit(current => DockCanvasEditing.Delete(current, selection), null);
            status.Text = cut ? "Cut. Paste on this canvas or another one." : "Copied. Paste on this canvas or another one.";
        }

        void AddBranch(bool sibling) => Run(() =>
        {
            if (selected is not { } id) throw new ArgumentException("Select an idea first.");
            Guid created = default;
            Commit(current =>
            {
                var result = DockCanvasInteraction.Branch(current, id, sibling);
                created = result.Selected;
                return result.Board;
            }, null);
            Select(created);
            FitBounds(DockCanvasEditing.Bounds(board.Items.Where(item => item.Id == id || item.Id == created)));
            BeginTextEdit(created);
        });

        void FindItems()
        {
            matches.Children.Clear();
            if (find.Text.Trim().Length == 0) return;
            var found = DockCanvasInteraction.Search(board, find.Text);
            matches.Children.Add(Text(found.Length == 0 ? "No matching items" : Plural(found.Length, "match", "matches"), 11, AssistantSecondary));
            foreach (var item in found)
            {
                var label = Text(item.Text.Length == 0 ? CanvasTitle(item.Kind) : item.Text.Replace('\n', ' '), 12, AssistantInk);
                label.TextTrimming = TextTrimming.CharacterEllipsis;
                var button = PlainButton(label, "Go to canvas item " + item.Text, () => GoTo(item));
                button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                matches.Children.Add(button);
            }
        }

        void GoTo(DeskBoardItem item)
        {
            Select(item.Id);
            FitBounds(DockCanvasEditing.Bounds(item));
            viewport.Focus();
        }

        void BeginTextEdit(Guid id)
        {
            FinishTextEdit(true);
            if (inlineEditor != null) return;
            var item = board.Items.FirstOrDefault(item => item.Id == id);
            if (item == null || !DockCanvasInteraction.CanEdit(item) || DockCanvasEditing.IsLocked(board, item)) return;
            Select(id);
            if (!items.TryGetValue(id, out var frame) || frame.Child is not Grid body) return;
            var input = Field("Edit canvas text", 12000);
            input.AcceptsReturn = true;
            input.TextWrapping = TextWrapping.Wrap;
            input.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
            input.Text = item.Text;
            input.Margin = new Thickness(3);
            input.Padding = new Thickness(6, 4, 6, 4);
            input.VerticalContentAlignment = VerticalAlignment.Top;
            input.FontSize = 14;
            body.Children[0].Visibility = Visibility.Hidden;
            body.Children.Add(input);
            inlineEditor = input;
            inlineId = id;
            input.PreviewKeyDown += (_, args) =>
            {
                if (args.Key == Key.Escape) { FinishTextEdit(false); args.Handled = true; viewport.Focus(); }
                else if (args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
                { FinishTextEdit(true); args.Handled = true; viewport.Focus(); }
                else if (args.Key == Key.Tab && Keyboard.Modifiers == ModifierKeys.None)
                { FinishTextEdit(true); args.Handled = true; AddBranch(false); }
            };
            input.LostKeyboardFocus += (_, _) => Dispatcher.BeginInvoke(() =>
            {
                if (inlineEditor == input && !input.IsKeyboardFocusWithin) FinishTextEdit(true);
            });
            status.Text = "Editing here · Ctrl+Enter saves · Esc cancels · Tab adds an idea";
            input.Focus(); input.SelectAll();
        }

        void FinishTextEdit(bool save)
        {
            if (inlineEditor is not { } input || inlineId is not { } id) return;
            var item = board.Items.FirstOrDefault(item => item.Id == id);
            if (save && item != null && item.Text != input.Text)
            {
                try
                {
                    var original = item.Text;
                    DockDeskspaces.ChangeCanvas(desk, boardId, current =>
                    {
                        var latest = current.Items.FirstOrDefault(entry => entry.Id == id);
                        if (latest == null || latest.Text != original && latest.Text != input.Text)
                            throw new InvalidOperationException("This item changed elsewhere. Copy your draft before pressing Esc to reload it.");
                        return DockCanvasInteraction.EditText(current, id, input.Text);
                    });
                    board = DockDeskspaces.FindCanvas(desk, boardId)!;
                    item = board.Items.First(entry => entry.Id == id);
                }
                catch (Exception error) when (DockActions.IsActionError(error)) { status.Text = error.Message; return; }
            }
            inlineEditor = null; inlineId = null;
            if (input.Parent is Grid body)
            {
                body.Children.Remove(input);
                if (item != null)
                {
                    var visual = CanvasVisual(item, null);
                    visual.IsHitTestVisible = false;
                    body.Children.RemoveAt(0);
                    body.Children.Insert(0, visual);
                }
            }
            status.Text = save ? "Saved" : "Edit cancelled";
            FindItems();
            if (pendingBoardRefresh) QueueBoardRefresh();
        }

        void Insert(DeskItemKind kind, string? text = null, string? image = null)
        {
            var center = new Point((viewport.ActualWidth / 2 - pan.X) / scale.ScaleX,
                (viewport.ActualHeight / 2 - pan.Y) / scale.ScaleY);
            var item = DockCanvas.Create(kind, center.X - 60, center.Y - 42, text, image);
            if (image != null && GetImage(image) is { } picture)
                item = item with { Height = 260d * picture.PixelHeight / Math.Max(picture.PixelHeight, picture.PixelWidth),
                    Width = 260d * picture.PixelWidth / Math.Max(picture.PixelHeight, picture.PixelWidth) };
            for (var index = 0; index < 32 && board.Items.Any(other => Math.Abs(item.X - other.X) < 22 && Math.Abs(item.Y - other.Y) < 22); index++)
                item = item with { X = item.X + 27, Y = item.Y + 27 };
            if (kind != DeskItemKind.Frame)
                item = item with { Frame = board.Items.LastOrDefault(frame => frame.Kind == DeskItemKind.Frame && !frame.Locked &&
                    DockCanvasEditing.Bounds(frame).Contains(DockCanvasGeometry.Center(item)))?.Id };
            Commit(current => current with { Items = [.. current.Items, item] }, item.Id);
        }

        void Fit()
        {
            var visible = board.Items.Where(item => item.From == null).ToArray();
            if (visible.Length == 0 || viewport.ActualWidth < 90 || viewport.ActualHeight < 90)
            {
                scale.ScaleX = scale.ScaleY = 1;
                pan.X = pan.Y = 28;
                return;
            }
            FitBounds(DockCanvasEditing.Bounds(visible));
        }

        void FitBounds(Rect bounds)
        {
            if (bounds.IsEmpty)
                return;
            var left = bounds.Left;
            var top = bounds.Top;
            var width = Math.Max(1, bounds.Width);
            var height = Math.Max(1, bounds.Height);
            // Leave room for the tool rail on the left and the floating controls top and bottom.
            const double railRoom = 72, edge = 24, bars = 56;
            var roomWidth = viewport.ActualWidth - railRoom - edge;
            var roomHeight = viewport.ActualHeight - 2 * bars;
            scale.ScaleX = scale.ScaleY = Math.Clamp(Math.Min(roomWidth / width, roomHeight / height), .15, 1.15);
            pan.X = railRoom + (roomWidth - width * scale.ScaleX) / 2 - left * scale.ScaleX;
            pan.Y = bars + (roomHeight - height * scale.ScaleY) / 2 - top * scale.ScaleY;
        }

        void Run(Action work)
        {
            status.Text = "";
            try { work(); }
            catch (Exception error) when (error is IOException or ArgumentException or InvalidOperationException or
                UnauthorizedAccessException or ExternalException or NotSupportedException)
            { status.Text = error.Message; }
        }

        void Commit(Func<DeskCanvas, DeskCanvas> edit, Guid? focus)
        {
            FinishTextEdit(true);
            if (inlineEditor != null) throw new InvalidOperationException("Finish or cancel the current text edit first.");
            var after = board;
            DockDeskspaces.ChangeCanvas(desk, boardId, saved => after = edit(saved));
            board = DockDeskspaces.FindCanvas(desk, boardId)!;
            selection.RemoveWhere(id => !board.Items.Any(item => item.Id == id));
            if (focus is { } id && !selection.Contains(id))
                Select(focus);
            else
            {
                selected = focus ?? (selection.Count == 0 ? null : selection.First());
                Draw(); Inspect();
            }
        }

        void Undo()
        {
            Run(() =>
            {
                FinishTextEdit(true);
                if (inlineEditor != null) throw new InvalidOperationException("Finish or cancel the current text edit first.");
                board = DockDeskspaces.StepCanvasHistory(desk, boardId, false);
                Select(null);
            });
        }

        void Redo() => Run(() => { FinishTextEdit(true); if (inlineEditor != null) throw new InvalidOperationException("Finish or cancel the current text edit first."); board = DockDeskspaces.StepCanvasHistory(desk, boardId, true); Select(null); });

        void DuplicateSelection() => Run(() =>
        {
            Guid[] next = [];
            Commit(current =>
            {
                var copy = DockCanvasEditing.Duplicate(current, selection);
                next = copy.Selected;
                return copy.Board;
            }, null);
            selection.UnionWith(next);
            selection.IntersectWith(next);
            selected = next.Length == 0 ? null : next[0];
            Draw(); Inspect();
        });

        void Select(Guid? id)
        {
            FinishTextEdit(true);
            if (inlineEditor != null) return;
            selected = id;
            selection.Clear();
            if (id is { } chosen)
                selection.UnionWith(DockCanvasEditing.Selection(board, [chosen]));
            Draw();
            Inspect();
        }

        BitmapSource? GetImage(string id)
        {
            if (!images.TryGetValue(id, out var image))
            {
                image = DockDeskImages.Open(id);
                images[id] = image;
            }
            return image;
        }

        void Choose(Guid id)
        {
            if (connectFrom is { } from && from != id && items.ContainsKey(id))
            {
                connectFrom = null;
                MarkTools();
                var arrow = DockCanvas.Create(DeskItemKind.Arrow, 0, 0) with { From = from, To = id };
                Run(() => Commit(current => current with { Items = [.. current.Items, arrow] }, arrow.Id));
            }
            else if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
            {
                var members = DockCanvasEditing.Selection(board, [id]);
                if (selection.Contains(id)) selection.ExceptWith(members); else selection.UnionWith(members);
                selected = selection.Count == 0 ? null : selection.First();
                Draw(); Inspect();
            }
            else if (selection.Contains(id) && selection.Count > 1)
            { selected = id; Draw(); Inspect(); }
            else
                Select(id);
        }

        void Draw()
        {
            FinishTextEdit(true);
            if (inlineEditor != null) return;
            drawing.Children.Clear();
            items.Clear();
            links.Clear();
            adornments.Clear();
            foreach (var item in board.Items.Where(entry => entry.From == null).OrderBy(entry => entry.Kind != DeskItemKind.Frame))
                AddVisual(item);
            // Connectors sit above the items they join, so an arrowhead is never hidden under a shape.
            foreach (var item in board.Items.Where(entry => entry.From != null))
            {
                var color = CanvasBrush(item.Color, AssistantSecondary);
                var width = Math.Clamp(item.BorderWidth * 1.3, 1, 16) + (item.Id == selected ? 1.2 : 0);
                var line = new Path { Stroke = color, StrokeThickness = width, StrokeDashArray = BoardDashes(item.Stroke),
                    StrokeDashCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, IsHitTestVisible = false };
                // A wide see-through twin makes a thin line easy to click.
                var hit = new Path { Stroke = Brushes.Transparent, StrokeThickness = Math.Max(14, width + 8), Cursor = Cursors.Hand };
                hit.MouseLeftButtonDown += (_, args) => { Choose(item.Id); args.Handled = true; };
                var end = new Polygon { Fill = color, IsHitTestVisible = false };
                var start = new Polygon { Fill = color, IsHitTestVisible = false };
                drawing.Children.Add(line);
                drawing.Children.Add(hit);
                drawing.Children.Add(end);
                drawing.Children.Add(start);
                links.Add((item, line, hit, end, start));
            }
            PositionLinks();
            Adorn();
            DrawMinimap();
            FindItems();
            drawnRevision = DockCanvasAgent.Revision(board);
        }

        void DrawMinimap()
        {
            minimap.Children.Clear();
            mapBounds = DockCanvasEditing.Bounds(board.Items);
            if (mapBounds.IsEmpty)
                return;
            mapBounds.Inflate(40, 40);
            var factor = Math.Min(150 / mapBounds.Width, 90 / mapBounds.Height);
            foreach (var entry in board.Items.Where(entry => entry.From == null))
            {
                var bounds = DockCanvasEditing.Bounds(entry);
                var block = new Rectangle { Width = Math.Max(2, bounds.Width * factor), Height = Math.Max(2, bounds.Height * factor),
                    Fill = entry.Kind == DeskItemKind.Frame ? Brushes.Transparent : CanvasBrush(entry.Color, AssistantSecondary),
                    Stroke = selection.Contains(entry.Id) ? AccentFill : AssistantRule, StrokeThickness = 1, IsHitTestVisible = false };
                Canvas.SetLeft(block, (bounds.Left - mapBounds.Left) * factor);
                Canvas.SetTop(block, (bounds.Top - mapBounds.Top) * factor);
                minimap.Children.Add(block);
            }
            var view = new Rectangle { Width = Math.Max(1, viewport.ActualWidth / scale.ScaleX * factor),
                Height = Math.Max(1, viewport.ActualHeight / scale.ScaleY * factor), Stroke = AssistantInk,
                StrokeThickness = 1, IsHitTestVisible = false };
            Canvas.SetLeft(view, (-pan.X / scale.ScaleX - mapBounds.Left) * factor);
            Canvas.SetTop(view, (-pan.Y / scale.ScaleY - mapBounds.Top) * factor);
            minimap.Children.Add(view);
        }

        // The item as it stands on screen right now, which differs from the saved one while it is being dragged.
        DeskBoardItem? Live(Guid? id)
        {
            if (id is not { } key || board.Items.FirstOrDefault(entry => entry.Id == key) is not { } item)
                return null;
            return items.TryGetValue(key, out var frame)
                ? item with { X = Canvas.GetLeft(frame), Y = Canvas.GetTop(frame), Width = frame.Width, Height = frame.Height }
                : item;
        }

        void PositionLinks()
        {
            ends.Clear();
            foreach (var (item, line, hit, endHead, startHead) in links)
            {
                if (Live(item.From) is not { } a || Live(item.To) is not { } b)
                    continue;
                var (fromSide, toSide) = DockCanvasGeometry.Ends(a, item.FromAnchor, b, item.ToAnchor);
                var start = DockCanvasGeometry.Anchor(a, fromSide);
                var finish = DockCanvasGeometry.Anchor(b, toSide);
                var startOut = DockCanvasGeometry.Normal(a, fromSide);
                var finishOut = DockCanvasGeometry.Normal(b, toSide);
                Geometry geometry;
                Vector arriving, leaving;
                switch (item.Route)
                {
                    case DeskRoute.Elbow:
                        var corners = DockCanvasGeometry.Elbow(start, startOut, finish, finishOut);
                        var figure = new PathFigure { StartPoint = corners[0] };
                        figure.Segments.Add(new PolyLineSegment(corners.Skip(1), true));
                        geometry = new PathGeometry([figure]);
                        arriving = -finishOut;
                        leaving = startOut;
                        break;
                    case DeskRoute.Curved:
                        var (first, second) = DockCanvasGeometry.Curve(start, startOut, finish, finishOut);
                        var curve = new PathFigure { StartPoint = start };
                        curve.Segments.Add(new BezierSegment(first, second, finish, true));
                        geometry = new PathGeometry([curve]);
                        arriving = -finishOut;
                        leaving = startOut;
                        break;
                    default:
                        geometry = new LineGeometry(start, finish);
                        arriving = finish - start;
                        leaving = finish - start;
                        break;
                }
                line.Data = geometry;
                hit.Data = geometry;
                var (atStart, atEnd) = BoardHeads(item);
                Arrowhead(endHead, finish, arriving, line.StrokeThickness, atEnd);
                Arrowhead(startHead, start, -leaving, line.StrokeThickness, atStart);
                ends[item.Id] = (start, finish);
            }
        }

        void AddVisual(DeskBoardItem item)
        {
            var shape = new Border { Width = item.Width, Height = item.Height, Background = Brushes.Transparent,
                BorderThickness = new Thickness(1), BorderBrush = selection.Contains(item.Id) ? AccentFill : Brushes.Transparent,
                Cursor = Cursors.SizeAll, ClipToBounds = true, Focusable = true,
                RenderTransformOrigin = new Point(.5, .5), RenderTransform = new RotateTransform(item.Rotation) };
            AutomationProperties.SetName(shape, CanvasTitle(item.Kind));
            var body = new Grid();
            var rendered = CanvasVisual(item, item.Image == null ? null : GetImage(item.Image));
            rendered.IsHitTestVisible = false;
            body.Children.Add(rendered);
            shape.Child = body;
            Canvas.SetLeft(shape, item.X);
            Canvas.SetTop(shape, item.Y);
            items[item.Id] = shape;
            drawing.Children.Add(shape);
            Point? drag = null;
            Guid[] moving = [];
            shape.MouseLeftButtonDown += (_, args) =>
            {
                if (args.ClickCount == 2 && DockCanvasInteraction.CanEdit(item) && !DockCanvasEditing.IsLocked(board, item))
                {
                    BeginTextEdit(item.Id);
                    args.Handled = true;
                    return;
                }
                if (connectFrom != null || Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) || DockCanvasEditing.IsLocked(board, item))
                    Choose(item.Id);
                else
                {
                    if (!selection.Contains(item.Id))
                    {
                        selection.Clear();
                        selection.UnionWith(DockCanvasEditing.Selection(board, [item.Id]));
                    }
                    moving = DockCanvasEditing.Selection(board, selection).Where(id =>
                        !DockCanvasEditing.IsLocked(board, board.Items.First(entry => entry.Id == id))).ToArray();
                    shape.Focus();
                    drag = args.GetPosition(drawing);
                    shape.CaptureMouse();
                }
                args.Handled = true;
            };
            shape.MouseMove += (_, args) =>
            {
                if (drag is not { } from || args.LeftButton != MouseButtonState.Pressed)
                    return;
                var delta = args.GetPosition(drawing) - from;
                foreach (var entry in board.Items.Where(entry => moving.Contains(entry.Id)))
                    if (items.TryGetValue(entry.Id, out var visual))
                    {
                        Canvas.SetLeft(visual, entry.X + delta.X);
                        Canvas.SetTop(visual, entry.Y + delta.Y);
                    }
                HideAdornments();
                PositionLinks();
            };
            shape.MouseLeftButtonUp += (_, args) =>
            {
                if (drag == null)
                    return;
                drag = null;
                shape.ReleaseMouseCapture();
                var x = Canvas.GetLeft(shape);
                var y = Canvas.GetTop(shape);
                if (Math.Abs(x - item.X) + Math.Abs(y - item.Y) > 3)
                    Run(() => Commit(current => DockCanvasEditing.Move(current, moving, x - item.X, y - item.Y), item.Id));
                else
                    Choose(item.Id);
                args.Handled = true;
            };
            if (item.Id == selected && selection.Count == 1 && !DockCanvasEditing.IsLocked(board, item))
            {
                var handle = new Thumb { Width = 13, Height = 13, Cursor = Cursors.SizeNWSE,
                    HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
                    Background = AccentFill };
                AutomationProperties.SetName(handle, "Resize item");
                body.Children.Add(handle);
                handle.DragStarted += (_, _) => HideAdornments();
                handle.DragDelta += (_, args) =>
                {
                    shape.Width = Math.Clamp(shape.Width + args.HorizontalChange / scale.ScaleX, 20, 1800);
                    shape.Height = Math.Clamp(shape.Height + args.VerticalChange / scale.ScaleY, 20, 1400);
                    PositionLinks();
                };
                handle.DragCompleted += (_, _) => Run(() => Update(item.Id,
                    entry => entry with { Width = shape.Width, Height = shape.Height }));
            }
        }

        void HideAdornments()
        {
            foreach (var element in adornments)
                element.Visibility = Visibility.Collapsed;
        }

        // Handles around the selection: the four connection points and a rotation handle on an item, or the two
        // ends of a connector. Dragging from a connection point onto another item clips an arrow between them.
        void Adorn()
        {
            if (selection.Count != 1 || Live(selected) is not { } item || DockCanvasEditing.IsLocked(board, item))
                return;
            if (item.From != null)
            {
                if (ends.TryGetValue(item.Id, out var line))
                {
                    AddEndHandle(item, line.Start, fromEnd: true, line.End);
                    AddEndHandle(item, line.End, fromEnd: false, line.Start);
                }
                return;
            }
            if (item.Kind is not (DeskItemKind.Line or DeskItemKind.Arrow or DeskItemKind.Ink))
                foreach (var side in DockCanvasGeometry.Sides)
                {
                    var spot = DockCanvasGeometry.Anchor(item, side);
                    var dot = Dot(spot, 12, AccentFill, $"Connect from the {side.ToString().ToLowerInvariant()} point");
                    dot.Cursor = Cursors.Cross;
                    var source = item;
                    var fromSide = side;
                    DragLine(dot, spot, source.Id, target =>
                    {
                        var (targetItem, targetSide) = target;
                        var arrow = DockCanvas.Create(DeskItemKind.Arrow, 0, 0) with
                        {
                            From = source.Id, To = targetItem.Id, FromAnchor = fromSide, ToAnchor = targetSide, Route = lastRoute
                        };
                        Run(() => Commit(current => current with { Items = [.. current.Items, arrow] }, arrow.Id));
                    });
                }

            // The rotation handle floats above the top edge and turns with the item.
            var center = DockCanvasGeometry.Center(item);
            var up = DockCanvasGeometry.Rotate(new Vector(0, -(item.Height / 2 + 26)), item.Rotation);
            var knob = Dot(center + up, 14, Brush("#F4EFE4"), "Rotate");
            knob.Cursor = Cursors.Hand;
            var stem = new Line { X1 = center.X + up.X * .62, Y1 = center.Y + up.Y * .62, X2 = center.X + up.X, Y2 = center.Y + up.Y,
                Stroke = AccentFill, StrokeThickness = 1.5, IsHitTestVisible = false };
            drawing.Children.Insert(drawing.Children.IndexOf(knob), stem);
            adornments.Add(stem);
            var turning = false;
            knob.MouseLeftButtonDown += (_, args) =>
            {
                turning = knob.CaptureMouse();
                args.Handled = true;
            };
            knob.MouseMove += (_, args) =>
            {
                if (!turning || !items.TryGetValue(item.Id, out var frame))
                    return;
                var pointer = args.GetPosition(drawing) - center;
                var angle = DockCanvasGeometry.SnapAngle(Math.Atan2(pointer.Y, pointer.X) * 180 / Math.PI + 90,
                    Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
                ((RotateTransform)frame.RenderTransform).Angle = angle;
                status.Text = $"{angle:0}°" + (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? "" : " · hold Shift to turn in 15° steps");
                foreach (var element in adornments.Where(element => element != knob && element != stem))
                    element.Visibility = Visibility.Collapsed;
            };
            knob.MouseLeftButtonUp += (_, args) =>
            {
                if (!turning)
                    return;
                turning = false;
                knob.ReleaseMouseCapture();
                args.Handled = true;
                if (items.TryGetValue(item.Id, out var frame))
                {
                    var angle = ((RotateTransform)frame.RenderTransform).Angle;
                    status.Text = "";
                    Run(() => Update(item.Id, entry => entry with { Rotation = angle }));
                }
            };
        }

        Ellipse Dot(Point center, double size, Brush fill, string label)
        {
            var dot = new Ellipse { Width = size / scale.ScaleX, Height = size / scale.ScaleX, Fill = fill,
                Stroke = Brush("#151412"), StrokeThickness = 1.5 / scale.ScaleX, ToolTip = label };
            AutomationProperties.SetName(dot, label);
            Canvas.SetLeft(dot, center.X - dot.Width / 2);
            Canvas.SetTop(dot, center.Y - dot.Height / 2);
            drawing.Children.Add(dot);
            adornments.Add(dot);
            return dot;
        }

        // The ends of a selected connector can be dragged to another point or another item.
        void AddEndHandle(DeskBoardItem connector, Point spot, bool fromEnd, Point anchoredAt)
        {
            var handle = Dot(spot, 13, Brush("#F4EFE4"), fromEnd ? "Move where the line starts" : "Move where the line ends");
            handle.Cursor = Cursors.Cross;
            var keep = fromEnd ? connector.To : connector.From;
            DragLine(handle, anchoredAt, keep, target =>
            {
                var (item, side) = target;
                Run(() => Update(connector.Id, entry => fromEnd
                    ? entry with { From = item.Id, FromAnchor = side }
                    : entry with { To = item.Id, ToAnchor = side }));
            }, hideLink: connector.Id);
        }

        // Drags a loose line from a fixed point; over an item it clips to that item's nearest connection point.
        void DragLine(FrameworkElement grip, Point fixedEnd, Guid? exclude, Action<(DeskBoardItem Item, DeskAnchor Side)> dropped,
            Guid? hideLink = null)
        {
            Line? preview = null;
            Ellipse? snap = null;
            (DeskBoardItem Item, DeskAnchor Side)? target = null;
            grip.MouseLeftButtonDown += (_, args) =>
            {
                if (!grip.CaptureMouse())
                    return;
                preview = new Line { X1 = fixedEnd.X, Y1 = fixedEnd.Y, X2 = fixedEnd.X, Y2 = fixedEnd.Y, Stroke = AccentFill,
                    StrokeThickness = 2 / scale.ScaleX, StrokeDashArray = new DoubleCollection([4, 3]), IsHitTestVisible = false };
                drawing.Children.Add(preview);
                if (hideLink is { } link && links.FirstOrDefault(entry => entry.Item.Id == link) is { Line: not null } shown)
                    shown.Line.Opacity = .25;
                args.Handled = true;
            };
            grip.MouseMove += (_, args) =>
            {
                if (preview == null)
                    return;
                var point = args.GetPosition(drawing);
                target = ItemAt(point, exclude) is { } over ? (over, DockCanvasGeometry.Nearest(over, point)) : null;
                var end = target is { } hit ? DockCanvasGeometry.Anchor(hit.Item, hit.Side) : point;
                preview.X2 = end.X;
                preview.Y2 = end.Y;
                if (snap != null)
                    drawing.Children.Remove(snap);
                snap = null;
                if (target != null)
                {
                    snap = new Ellipse { Width = 16 / scale.ScaleX, Height = 16 / scale.ScaleX, Stroke = AccentFill,
                        StrokeThickness = 2.5 / scale.ScaleX, IsHitTestVisible = false };
                    Canvas.SetLeft(snap, end.X - snap.Width / 2);
                    Canvas.SetTop(snap, end.Y - snap.Height / 2);
                    drawing.Children.Add(snap);
                }
                status.Text = target == null ? "Drop on another item to clip the line to it." : "";
            };
            grip.MouseLeftButtonUp += (_, args) =>
            {
                if (preview == null)
                    return;
                grip.ReleaseMouseCapture();
                drawing.Children.Remove(preview);
                if (snap != null)
                    drawing.Children.Remove(snap);
                preview = null;
                snap = null;
                args.Handled = true;
                if (target is { } chosen)
                    dropped(chosen);
                else
                    Draw();
                target = null;
            };
        }

        // The topmost item under a point, allowing for rotation and a small margin so edges are easy to hit.
        DeskBoardItem? ItemAt(Point point, Guid? exclude)
        {
            foreach (var item in board.Items.Where(entry => entry.From == null && entry.Id != exclude &&
                         entry.Kind is not (DeskItemKind.Line or DeskItemKind.Arrow or DeskItemKind.Ink)).Reverse())
            {
                var local = DockCanvasGeometry.Rotate(point - DockCanvasGeometry.Center(item), -item.Rotation);
                if (Math.Abs(local.X) <= item.Width / 2 + 10 && Math.Abs(local.Y) <= item.Height / 2 + 10)
                    return item;
            }
            return null;
        }

        void Inspect()
        {
            sidebar.Children.Clear();
            if (selection.Count > 0)
            {
                var commands = new WrapPanel();
                commands.Children.Add(QuietButton("Duplicate selection", DuplicateSelection));
                commands.Children.Add(QuietButton("Copy", () => Run(() => CopySelection(false))));
                commands.Children.Add(QuietButton("Cut", () => Run(() => CopySelection(true))));
                commands.Children.Add(QuietButton("Fit selection", () => FitBounds(DockCanvasEditing.Bounds(board.Items.Where(item => selection.Contains(item.Id))))));
                commands.Children.Add(QuietButton("Group", () => Run(() => Commit(current => DockCanvasEditing.Group(current, selection), selected))));
                commands.Children.Add(QuietButton("Ungroup", () => Run(() => Commit(current => DockCanvasEditing.Group(current, selection, true), selected))));
                commands.Children.Add(QuietButton("Lock", () => Run(() => Commit(current => DockCanvasEditing.Lock(current, selection, true), selected))));
                commands.Children.Add(QuietButton("Unlock", () => Run(() => Commit(current => DockCanvasEditing.Lock(current, selection, false), selected))));
                commands.Children.Add(QuietButton("Frame selection", () => Run(() => Commit(current => DockCanvasEditing.FrameSelection(current, selection, "Section"), null))));
                commands.Children.Add(QuietButton("Agent task", () => ShowCanvasTask(desk, boardId, selection.ToArray())));
                foreach (FrameworkElement command in commands.Children) command.Margin = new Thickness(0, 0, 12, 6);
                sidebar.Children.Add(commands);
                if (selection.Count > 1 && board.Items.FirstOrDefault(entry => entry.Id == selected)?.Kind != DeskItemKind.Frame)
                {
                    sidebar.Children.Add(SectionTitle($"{selection.Count} selected"));
                    var align = new ComboBox { ItemsSource = Enum.GetValues<CanvasAlignment>(), SelectedIndex = 0 };
                    AutomationProperties.SetName(align, "Selection alignment");
                    sidebar.Children.Add(align);
                    sidebar.Children.Add(ActionButton("Align selection", () => Run(() => Commit(current =>
                        DockCanvasEditing.Align(current, selection, (CanvasAlignment)align.SelectedItem), selected))));
                    sidebar.Children.Add(QuietButton("Remove selection", () => Run(() => Commit(current => DockCanvasEditing.Delete(current, selection), null))));
                    sidebar.Children.Add(status);
                    return;
                }
            }
            if (board.Items.FirstOrDefault(item => item.Id == selected) is not { } item)
            {
                var name = Field("Project canvas name", 100);
                name.Text = board.Name;
                var hint = Text("Double-click to edit text. Hold Space or middle-drag to pan. Scroll to zoom. N adds a note, T adds text. Tab adds a mind-map branch and Enter adds a sibling. Copy and paste selections between canvases.", 12, AssistantSecondary);
                hint.TextWrapping = TextWrapping.Wrap;
                hint.Margin = new Thickness(0, 0, 0, 14);
                sidebar.Children.Add(hint);
                sidebar.Children.Add(Labeled("Name", name));
                foreach (var section in board.Items.Where(entry => entry.Kind == DeskItemKind.Frame))
                    sidebar.Children.Add(QuietButton("Go to " + section.Text, () => { Select(section.Id); FitBounds(DockCanvasEditing.Bounds(section)); }));
                sidebar.Children.Add(QuietButton("Save canvas name", () => Run(() =>
                {
                    Commit(current => current with { Name = DockDeskspaces.Label(name.Text) }, null);
                    window.Title = board.Name;
                })));
                // Deleting asks by changing the button rather than opening a message box.
                var remove = QuietButton(deleteArmed ? $"Yes, delete {board.Name}" : "Delete canvas", () =>
                {
                    if (!deleteArmed)
                    {
                        deleteArmed = true;
                        Inspect();
                        return;
                    }
                    deleteArmed = false;
                    Run(() =>
                    {
                        DockDeskspaces.RemoveCanvas(desk, boardId);
                        back();
                    });
                });
                if (deleteArmed)
                    remove.Foreground = bad;
                sidebar.Children.Add(remove);
                if (deleteArmed)
                    sidebar.Children.Add(QuietButton("Keep it", () =>
                    {
                        deleteArmed = false;
                        Inspect();
                    }));
                sidebar.Children.Add(status);
                return;
            }

            if (DockCanvasEditing.IsLocked(board, item))
            {
                sidebar.Children.Add(Text("Locked", 13, AssistantSecondary));
                sidebar.Children.Add(status);
                return;
            }

            sidebar.Children.Add(SectionTitle(CanvasTitle(item.Kind) + (item.From != null ? " (connector)" : "")));
            if (DockCanvasInteraction.CanEdit(item))
                sidebar.Children.Add(QuietButton("Edit on canvas (F2)", () => BeginTextEdit(item.Id)));
            if (item.Kind is DeskItemKind.Sticky or DeskItemKind.Text or DeskItemKind.Rectangle or DeskItemKind.Ellipse or DeskItemKind.Diamond)
            {
                var ideas = new WrapPanel();
                ideas.Children.Add(QuietButton("Add branch · Tab", () => AddBranch(false)));
                ideas.Children.Add(QuietButton("Add sibling · Enter", () => AddBranch(true)));
                foreach (FrameworkElement command in ideas.Children) command.Margin = new Thickness(0, 0, 12, 6);
                sidebar.Children.Add(ideas);
            }
            if (item.Source?.StartsWith("dock-job:", StringComparison.Ordinal) == true && Guid.TryParse(item.Source[9..], out var sourceJob))
                sidebar.Children.Add(QuietButton("Open source job", () => ShowJobDetails(sourceJob)));
            var hasText = item.Kind is not (DeskItemKind.Image or DeskItemKind.Ink or DeskItemKind.Line or DeskItemKind.Arrow);
            if (hasText)
            {
                var text = Field("Canvas item content", 12_000);
                text.AcceptsReturn = true;
                text.TextWrapping = TextWrapping.Wrap;
                text.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                text.Height = item.Kind is DeskItemKind.Chart or DeskItemKind.Table ? 120 : 70;
                text.Text = item.Text;
                var caption = item.Kind switch
                {
                    DeskItemKind.Chart => "One label,value on each line",
                    DeskItemKind.Table => "Rows of tab- or comma-separated cells",
                    DeskItemKind.Sticker => "Sticker",
                    _ => "Text"
                };
                // Text is saved when you click away from it, like a note.
                text.LostKeyboardFocus += (_, _) =>
                {
                    if (text.Text == item.Text)
                        return;
                    if (item.Kind == DeskItemKind.Chart && DockCanvas.Chart(text.Text).Length == 0)
                    {
                        status.Text = "Add at least one label,value row.";
                        return;
                    }
                    var value = text.Text;
                    Dispatcher.BeginInvoke(() => Run(() => Update(item.Id, entry => entry with { Text = value })));
                };
                sidebar.Children.Add(Labeled(caption, text));
                if (item.Kind == DeskItemKind.Sticker)
                {
                    var stickers = new WrapPanel();
                    foreach (var symbol in new[] { "⭐", "💡", "📌", "🎯", "❤️", "⚡", "🌱", "🚀", "🎨", "🧩" })
                        stickers.Children.Add(QuietButton(symbol, () => Run(() => Update(item.Id, entry => entry with { Text = symbol }))));
                    sidebar.Children.Add(stickers);
                }
            }

            var isShape = item.Kind is DeskItemKind.Rectangle or DeskItemKind.Ellipse or DeskItemKind.Diamond;
            var isLine = item.From != null || item.Kind is DeskItemKind.Line or DeskItemKind.Arrow;
            if (isShape)
            {
                sidebar.Children.Add(Picker("Fill", item.Fill, allowNone: true, pick => Change(entry => entry with { Fill = pick })));
                sidebar.Children.Add(Picker("Border", item.BorderColor ?? item.Color, allowNone: false,
                    pick => Change(entry => entry with { BorderColor = pick })));
                sidebar.Children.Add(Choice("Border width", ["None", "Thin", "Medium", "Thick"], [0, 1.5, 3, 6], item.BorderWidth,
                    value => Change(entry => entry with { BorderWidth = value })));
                sidebar.Children.Add(StrokeChoice());
                sidebar.Children.Add(Picker("Text colour", item.Color, allowNone: false, pick => Change(entry => entry with { Color = pick! })));
            }
            else
            {
                sidebar.Children.Add(Picker(isLine ? "Line colour" : "Colour", item.Color, allowNone: false,
                    pick => Change(entry => entry with { Color = pick! })));
            }
            if (isLine || item.Kind == DeskItemKind.Ink)
            {
                sidebar.Children.Add(Choice("Line width", ["Thin", "Medium", "Thick", "Heavy"], [1, 2, 3.5, 6], item.BorderWidth,
                    value => Change(entry => entry with { BorderWidth = value })));
                sidebar.Children.Add(StrokeChoice());
            }
            if (isLine)
            {
                var heads = item.Heads != DeskHeads.Default ? item.Heads
                    : item.Kind == DeskItemKind.Line && item.From == null ? DeskHeads.None : DeskHeads.End;
                sidebar.Children.Add(Choice("Arrowheads", ["None", "End", "Start", "Both"],
                    [(double)DeskHeads.None, (double)DeskHeads.End, (double)DeskHeads.Start, (double)DeskHeads.Both], (double)heads,
                    value => Change(entry => entry with { Heads = (DeskHeads)(int)value, Reverse = false })));
            }
            if (item.From != null)
            {
                sidebar.Children.Add(Choice("Path", ["Straight", "Elbow", "Curved"], [0, 1, 2], (double)item.Route, value =>
                {
                    lastRoute = (DeskRoute)(int)value;
                    Change(entry => entry with { Route = lastRoute });
                }));
                string[] sides = ["Auto", "Top", "Right", "Bottom", "Left"];
                double[] values = [0, 1, 2, 3, 4];
                sidebar.Children.Add(Choice("Starts at", sides, values, (double)item.FromAnchor,
                    value => Change(entry => entry with { FromAnchor = (DeskAnchor)(int)value })));
                sidebar.Children.Add(Choice("Ends at", sides, values, (double)item.ToAnchor,
                    value => Change(entry => entry with { ToAnchor = (DeskAnchor)(int)value })));
            }
            else if (item.Kind is DeskItemKind.Line or DeskItemKind.Arrow)
                sidebar.Children.Add(Choice("Direction", ["↗", "↘", "→", "↓"], [0, 1, 2, 3], (double)item.Angle,
                    value => Change(entry => entry with { Angle = (DeskLineAngle)(int)value })));

            if (item.From == null)
            {
                sidebar.Children.Add(Caption("Rotation"));
                var angle = Field("Rotation in degrees", 4);
                angle.Width = 56;
                angle.Text = item.Rotation.ToString("0", CultureInfo.CurrentCulture);
                angle.KeyDown += (_, args) =>
                {
                    if (args.Key != Key.Enter)
                        return;
                    args.Handled = true;
                    if (double.TryParse(angle.Text.TrimEnd('°'), NumberStyles.Float, CultureInfo.CurrentCulture, out var degrees))
                        Change(entry => entry with { Rotation = DockCanvasGeometry.SnapAngle(degrees) });
                    else
                        status.Text = "Enter the rotation in degrees, such as 45.";
                };
                var turn = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
                turn.Children.Add(angle);
                foreach (var (label, step) in new[] { ("−15°", -15d), ("+15°", 15d), ("+90°", 90d) })
                {
                    var button = QuietButton(label, () => Change(entry => entry with { Rotation = DockCanvasGeometry.SnapAngle(entry.Rotation + step, true) }));
                    button.Margin = new Thickness(10, 0, 0, 0);
                    turn.Children.Add(button);
                }
                var reset = QuietButton("Straighten", () => Change(entry => entry with { Rotation = 0 }));
                reset.Margin = new Thickness(10, 0, 0, 0);
                turn.Children.Add(reset);
                sidebar.Children.Add(turn);
            }

            var actions = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
            if (item.From == null)
            {
                actions.Children.Add(Gap(QuietButton("Duplicate", DuplicateSelection)));
                actions.Children.Add(Gap(QuietButton("Bring to front", () => Run(() => Commit(current => current with
                    { Items = [.. current.Items.Where(entry => entry.Id != item.Id), current.Items.First(entry => entry.Id == item.Id)] }, item.Id)))));
            }
            var removeItem = QuietButton("Remove", () => Run(() => Commit(current => DockCanvasEditing.Delete(current, [item.Id]), null)));
            removeItem.Foreground = bad;
            actions.Children.Add(removeItem);
            sidebar.Children.Add(actions);
            sidebar.Children.Add(status);

            void Change(Func<DeskBoardItem, DeskBoardItem> edit) => Run(() => Update(item.Id, edit));

            FrameworkElement StrokeChoice() => Choice("Line style", ["Solid", "Dashed", "Dotted"], [0, 1, 2], (double)item.Stroke,
                value => Change(entry => entry with { Stroke = (DeskStroke)(int)value }));

            static FrameworkElement Gap(FrameworkElement element)
            {
                element.Margin = new Thickness(0, 0, 14, 0);
                return element;
            }
        }

        // One row per colour: its name and current swatch. A click opens the palette under it; only one is open at a time.
        FrameworkElement Picker(string label, string? current, bool allowNone, Action<string?> pick)
        {
            var open = openPicker == label;
            var panel = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
            var row = new DockPanel();
            var chevron = DockGlyph(open ? 0xE70E : 0xE70D, 10, AssistantFaint);
            chevron.VerticalAlignment = VerticalAlignment.Center;
            chevron.Margin = new Thickness(8, 0, 0, 0);
            DockPanel.SetDock(chevron, Dock.Right);
            row.Children.Add(chevron);
            var swatch = new Border { Width = 22, Height = 18, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1),
                BorderBrush = Brush("#33FFFFFF"), Background = DockCanvasGeometry.IsColor(current) ? CanvasBrush(current!, AssistantInk) : Brushes.Transparent };
            DockPanel.SetDock(swatch, Dock.Right);
            row.Children.Add(swatch);
            var note = current switch { null => " · soft tint", "none" => " · none", _ => "" };
            var name = Text(label + note, 12, AssistantSecondary);
            name.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(name);
            var header = PlainButton(row, (open ? "Close " : "Choose ") + label.ToLowerInvariant(), () =>
            {
                openPicker = open ? null : label;
                Inspect();
            });
            header.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            header.Margin = new Thickness(-8, 0, -8, 0);
            panel.Children.Add(header);
            if (open)
                panel.Children.Add(Spaced(CanvasPalette(current, allowNone, pick), 0, 6));
            return panel;
        }

        TextBlock Caption(string label)
        {
            var caption = Text(label, 11, AssistantFaint);
            caption.Margin = new Thickness(0, 10, 0, 4);
            return caption;
        }

        // A labelled segmented choice. The closest value is shown as chosen, so older items with in-between widths still mark one.
        FrameworkElement Choice(string label, string[] labels, double[] values, double current, Action<double> choose)
        {
            var nearest = Array.IndexOf(values, values.MinBy(value => Math.Abs(value - current)));
            var panel = new StackPanel();
            panel.Children.Add(Caption(label));
            panel.Children.Add(Segmented(label, labels, nearest, index => choose(values[index])));
            return panel;
        }

        void Update(Guid id, Func<DeskBoardItem, DeskBoardItem> edit) =>
            Commit(current => current with { Items = current.Items.Select(item => item.Id == id && !DockCanvasEditing.IsLocked(current, item)
                ? edit(item) : item).ToArray() }, id);
    }

    // A small rounded card that floats over the board, for the tool rail and the zoom and edit controls.
    private Border Floating(UIElement child, HorizontalAlignment horizontal, VerticalAlignment vertical) => new()
    {
        Child = child, HorizontalAlignment = horizontal, VerticalAlignment = vertical,
        Background = SystemParameters.HighContrast ? SystemColors.WindowBrush : controlFill,
        BorderBrush = AssistantRule, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10),
        Padding = new Thickness(3)
    };

    private Button ChipIcon(int glyph, string label, Action action)
    {
        var button = IconButton(glyph, label, action);
        button.Width = 32;
        button.Height = 30;
        button.Margin = new Thickness(0);
        return button;
    }

    // Tool icons drawn as the thing they make, so a rectangle tool looks like a rectangle.
    private FrameworkElement CanvasToolIcon(string tool)
    {
        var ink = SystemParameters.HighContrast ? SystemColors.ControlTextBrush : AssistantInk;
        var soft = SystemParameters.HighContrast ? SystemColors.ControlTextBrush : AssistantSecondary;
        FrameworkElement Glyph(int code) => DockGlyph(code, 15, ink);
        var canvas = new Canvas { Width = 18, Height = 18 };
        switch (tool)
        {
            case "pen":
                canvas.Children.Add(new Polyline { Points = new PointCollection { new(2, 13), new(5, 7), new(8, 12), new(11, 5), new(14, 11), new(16.5, 6) },
                    Stroke = ink, StrokeThickness = 1.8, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round });
                return canvas;
            case "connect": return Glyph(0xE71B);
            case nameof(DeskItemKind.Sticky):
                canvas.Children.Add(new Polygon { Points = new PointCollection { new(2, 2), new(16, 2), new(16, 12), new(12, 16), new(2, 16) },
                    Fill = Brush("#E7BF68") });
                canvas.Children.Add(new Polygon { Points = new PointCollection { new(16, 12), new(12, 12), new(12, 16) }, Fill = Brush("#B8913F") });
                return canvas;
            case nameof(DeskItemKind.Text):
                return new TextBlock { Text = "T", FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = ink,
                    FontFamily = new FontFamily("Georgia"), HorizontalAlignment = HorizontalAlignment.Center };
            case nameof(DeskItemKind.Rectangle):
                canvas.Children.Add(Place(new Rectangle { Width = 15, Height = 12, Stroke = ink, StrokeThickness = 1.6, RadiusX = 2, RadiusY = 2 }, 1.5, 3));
                return canvas;
            case nameof(DeskItemKind.Ellipse):
                canvas.Children.Add(Place(new Ellipse { Width = 15, Height = 13, Stroke = ink, StrokeThickness = 1.6 }, 1.5, 2.5));
                return canvas;
            case nameof(DeskItemKind.Diamond):
                canvas.Children.Add(new Polygon { Points = new PointCollection { new(9, 1.5), new(16.5, 9), new(9, 16.5), new(1.5, 9) },
                    Stroke = ink, StrokeThickness = 1.6 });
                return canvas;
            case nameof(DeskItemKind.Line):
                canvas.Children.Add(new Line { X1 = 2, Y1 = 16, X2 = 16, Y2 = 2, Stroke = ink, StrokeThickness = 1.8,
                    StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
                return canvas;
            case nameof(DeskItemKind.Arrow):
                canvas.Children.Add(new Line { X1 = 2, Y1 = 16, X2 = 14, Y2 = 4, Stroke = ink, StrokeThickness = 1.8,
                    StrokeStartLineCap = PenLineCap.Round });
                canvas.Children.Add(new Polygon { Points = new PointCollection { new(16.5, 1.5), new(15.5, 9), new(9, 2.5) }, Fill = ink });
                return canvas;
            case nameof(DeskItemKind.Sticker): return Glyph(0xE734);
            case nameof(DeskItemKind.Image): return Glyph(0xEB9F);
            case nameof(DeskItemKind.Chart):
                foreach (var (x, height) in new[] { (2.0, 7.0), (7.5, 13.0), (13.0, 10.0) })
                    canvas.Children.Add(Place(new Rectangle { Width = 4, Height = height, Fill = x == 7.5 ? AccentFill : soft, RadiusX = 1, RadiusY = 1 },
                        x, 16 - height));
                return canvas;
            case nameof(DeskItemKind.Table):
                canvas.Children.Add(Place(new Rectangle { Width = 15, Height = 13, Stroke = ink, StrokeThickness = 1.4, RadiusX = 1.5, RadiusY = 1.5 }, 1.5, 2.5));
                canvas.Children.Add(new Line { X1 = 1.5, X2 = 16.5, Y1 = 7, Y2 = 7, Stroke = ink, StrokeThickness = 1.2 });
                canvas.Children.Add(new Line { X1 = 7, X2 = 7, Y1 = 2.5, Y2 = 15.5, Stroke = ink, StrokeThickness = 1.2 });
                return canvas;
            default: return Glyph(0xE710);
        }

        static UIElement Place(FrameworkElement element, double left, double top)
        {
            Canvas.SetLeft(element, left);
            Canvas.SetTop(element, top);
            return element;
        }
    }

    // An arrowhead whose size follows the line's thickness, pointing along the direction the line arrives in.
    private static void Arrowhead(Polygon head, Point tip, Vector direction, double thickness, bool show)
    {
        head.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (!show || direction.Length < .001)
            return;
        direction.Normalize();
        var across = new Vector(-direction.Y, direction.X);
        var length = 9 + thickness * 2.2;
        var half = 4 + thickness * 1.2;
        head.Points = new PointCollection([tip, tip - direction * length + across * half, tip - direction * length - across * half]);
    }

    // The dock's own colour first, then each canvas hue, every one from a pale tint to a deep shade and then the same
    // steps muted; a row of neutrals; and a box for any other hex colour.
    private FrameworkElement CanvasPalette(string? current, bool allowNone, Action<string?> pick)
    {
        var panel = new StackPanel();
        string[] hues = [chosenAccent.Hex, "#DE6F6F", "#E7BF68", "#A9BE83", "#8BC6B1", "#8BB5DA", "#9C8BDA", "#D58BC4"];
        string[] neutrals = ["#FFFFFF", "#E6E4DF", "#C4C1BA", "#9A968F", "#716D66", "#4D4A45", "#33312D", "#22201E", "#141311", "#000000"];
        var rows = hues.Select(DockCanvasGeometry.Shades).Append(neutrals).ToArray();
        for (var row = 0; row < rows.Length; row++)
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 2) };
            foreach (var hex in rows[row])
                line.Children.Add(Swatch(hex, row == 0 ? "Dock colour" : null));
            panel.Children.Add(line);
        }
        var custom = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        if (allowNone)
        {
            var none = QuietButton("No fill", () => pick("none"));
            none.Margin = new Thickness(0, 0, 12, 0);
            if (current == "none")
                none.Foreground = AssistantInk;
            custom.Children.Add(none);
        }
        var hexBox = Field("Any hex colour", 7);
        hexBox.Width = 78;
        hexBox.Text = DockCanvasGeometry.IsColor(current) ? current! : "";
        hexBox.Tag = "#RRGGBB";
        hexBox.KeyDown += (_, args) =>
        {
            if (args.Key != Key.Enter)
                return;
            args.Handled = true;
            var value = hexBox.Text.Trim();
            if (!value.StartsWith('#'))
                value = "#" + value;
            if (DockCanvasGeometry.IsColor(value))
                pick(value.ToUpperInvariant());
        };
        custom.Children.Add(hexBox);
        panel.Children.Add(custom);
        return panel;

        FrameworkElement Swatch(string hex, string? family)
        {
            var on = string.Equals(hex, current, StringComparison.OrdinalIgnoreCase);
            var chip = new Border
            {
                Width = 20, Height = 20, CornerRadius = new CornerRadius(5), Background = CanvasBrush(hex, AssistantInk),
                BorderThickness = new Thickness(on ? 2 : 1), BorderBrush = on ? AssistantInk : Brush("#22FFFFFF")
            };
            var button = PlainButton(chip, $"{family ?? "Colour"} {hex}", () => pick(hex));
            button.Padding = new Thickness(0);
            button.Margin = new Thickness(0, 0, 2, 0);
            button.ToolTip = hex;
            if (on)
                AutomationProperties.SetItemStatus(button, "Chosen");
            return button;
        }
    }

    private static double EdgeInset(Border frame, Vector vector) => Math.Min(
        frame.Width / (2 * Math.Max(0.001, Math.Abs(vector.X))),
        frame.Height / (2 * Math.Max(0.001, Math.Abs(vector.Y))));

    private static string CanvasTitle(DeskItemKind kind) => kind == DeskItemKind.Ink ? "Drawing" :
        CanvasTools.First(item => item.Kind == kind).Title;
}
