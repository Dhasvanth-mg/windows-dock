using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace WindowsDock;

public partial class DashboardWindow
{
    private void ShowCanvasFiles(Guid? space, Guid id)
    {
        var board = DockDeskspaces.FindCanvas(space, id);
        if (board == null)
            return;
        var (window, content, _) = CreateDockPanel("Canvas files and versions", board.Name, 560, 0xE74E, accent,
            backAction: () => ShowProjectCanvas(space, id), backLabel: "Back to canvas");
        var feedback = Text("", 12, AssistantSecondary);
        feedback.TextWrapping = TextWrapping.Wrap;
        var resolution = new ComboBox { ItemsSource = new[] { "1×", "2×", "3×" }, SelectedIndex = 0 };
        AutomationProperties.SetName(resolution, "Canvas export scale");
        content.Children.Add(Labeled("Image scale", resolution));
        foreach (var format in new[] { "PNG image", "PDF", "Editable backup" })
            content.Children.Add(ActionButton("Export " + format, () => Run(() =>
            {
                var extension = format == "PNG image" ? "png" : format == "PDF" ? "pdf" : "dockboard";
                var dialog = new SaveFileDialog { Filter = format + "|*." + extension, FileName = string.Concat(board.Name.Select(ch =>
                    System.IO.Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch)) + "." + extension };
                if (dialog.ShowDialog(DialogOwner(window)) != true)
                    return;
                var temporary = dialog.FileName + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    var current = DockDeskspaces.FindCanvas(space, id)!;
                    if (extension == "dockboard")
                        DockCanvasArchive.Export(current, temporary);
                    else
                        SaveCanvasRender(current, temporary, extension == "pdf", resolution.SelectedIndex + 1);
                    File.Move(temporary, dialog.FileName, true);
                    feedback.Text = "Export saved.";
                }
                finally { if (File.Exists(temporary)) File.Delete(temporary); }
            })));
        content.Children.Add(QuietButton("Import editable backup", () => Run(() =>
            ImportCanvasBackup(window))));
        var versions = new ComboBox { DisplayMemberPath = nameof(CanvasVersionChoice.Label), ItemsSource = (board.Undo ?? [])
            .Concat(board.Redo ?? []).OrderByDescending(version => version.At)
            .Select(version => new CanvasVersionChoice(version.Id, version.At.ToLocalTime().ToString("g") + " · " + version.Name)).ToArray() };
        AutomationProperties.SetName(versions, "Canvas version");
        content.Children.Add(Labeled("Recent versions", versions));
        content.Children.Add(ActionButton("Restore selected version", () => Run(() =>
        {
            if (versions.SelectedItem is not CanvasVersionChoice selected)
                throw new ArgumentException("Choose a saved version.");
            DockDeskspaces.ChangeCanvas(space, id, current => DockCanvasHistory.Restore(current, selected.Id));
            ShowProjectCanvas(space, id);
        })));
        content.Children.Add(feedback);
        window.Show();

        void Run(Action action)
        {
            try { action(); }
            catch (Exception error) when (DockActions.IsActionError(error) || error is System.IO.InvalidDataException)
            { feedback.Text = error.Message; }
        }
    }

    private sealed record CanvasVersionChoice(Guid Id, string Label);

    private void ImportCanvasBackup(Window owner)
    {
        var dialog = new OpenFileDialog { Filter = "Canvas backup|*.dockboard", CheckFileExists = true };
        if (dialog.ShowDialog(DialogOwner(owner)) == true)
            ShowProjectCanvas(null, DockCanvasArchive.Import(dialog.FileName).Id);
    }

    private void SaveCanvasRender(DeskCanvas board, string path, bool pdf, double scale)
    {
        var bounds = DockCanvasEditing.Bounds(board.Items);
        if (bounds.IsEmpty)
            bounds = new Rect(0, 0, 640, 420);
        bounds.Inflate(24, 24);
        var pixels = bounds.Width * bounds.Height * scale * scale;
        if (bounds.Width * scale > 8192 || bounds.Height * scale > 8192 || pixels > 32000000)
            throw new ArgumentException("Choose a smaller image scale or export a smaller board.");
        var drawing = new Canvas { Width = bounds.Width, Height = bounds.Height, Background = assistantInset, ClipToBounds = true };
        foreach (var item in board.Items.Where(item => item.From == null).OrderBy(item => item.Kind != DeskItemKind.Frame))
        {
            var shape = new Border { Width = item.Width, Height = item.Height,
                RenderTransformOrigin = new Point(.5, .5), RenderTransform = new RotateTransform(item.Rotation),
                Child = CanvasVisual(item, DockDeskImages.Open(item.Image)) };
            Canvas.SetLeft(shape, item.X - bounds.X);
            Canvas.SetTop(shape, item.Y - bounds.Y);
            drawing.Children.Add(shape);
        }
        var byId = board.Items.ToDictionary(item => item.Id);
        foreach (var item in board.Items.Where(item => item.From != null && item.To != null))
        {
            if (!byId.TryGetValue(item.From!.Value, out var from) || !byId.TryGetValue(item.To!.Value, out var to))
                continue;
            var sides = DockCanvasGeometry.Ends(from, item.FromAnchor, to, item.ToAnchor);
            var start = DockCanvasGeometry.Anchor(from, sides.From) - new Vector(bounds.X, bounds.Y);
            var end = DockCanvasGeometry.Anchor(to, sides.To) - new Vector(bounds.X, bounds.Y);
            var first = DockCanvasGeometry.Normal(from, sides.From);
            var last = DockCanvasGeometry.Normal(to, sides.To);
            var figure = new PathFigure { StartPoint = start };
            if (item.Route == DeskRoute.Curved)
            {
                var controls = DockCanvasGeometry.Curve(start, first, end, last);
                figure.Segments.Add(new BezierSegment(controls.First, controls.Second, end, true));
            }
            else
                foreach (var point in item.Route == DeskRoute.Elbow ? DockCanvasGeometry.Elbow(start, first, end, last).Skip(1) : [end])
                    figure.Segments.Add(new LineSegment(point, true));
            var color = CanvasBrush(item.Color, AssistantInk);
            drawing.Children.Add(new System.Windows.Shapes.Path { Data = new PathGeometry([figure]), Stroke = color,
                StrokeThickness = item.BorderWidth, StrokeDashArray = BoardDashes(item.Stroke) });
            var heads = BoardHeads(item);
            var head = new Polygon { Fill = color };
            Arrowhead(head, end, item.Route == DeskRoute.Straight ? end - start : -last, item.BorderWidth, heads.End);
            drawing.Children.Add(head);
            var tail = new Polygon { Fill = color };
            Arrowhead(tail, start, item.Route == DeskRoute.Straight ? start - end : -first, item.BorderWidth, heads.Start);
            drawing.Children.Add(tail);
        }
        drawing.Measure(bounds.Size);
        drawing.Arrange(new Rect(bounds.Size));
        drawing.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(bounds.Width * scale), (int)Math.Ceiling(bounds.Height * scale),
            96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bitmap.Render(drawing);
        BitmapEncoder encoder = pdf ? new JpegBitmapEncoder { QualityLevel = 92 } : new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var bytes = new MemoryStream();
        encoder.Save(bytes);
        if (pdf)
            SaveCanvasPdf(path, bytes.ToArray(), bitmap.PixelWidth, bitmap.PixelHeight);
        else
            File.WriteAllBytes(path, bytes.ToArray());
    }

    private static void SaveCanvasPdf(string path, byte[] image, int width, int height)
    {
        using var output = new FileStream(path, FileMode.CreateNew);
        var offsets = new List<long> { 0 };
        void Write(string value) => output.Write(Encoding.ASCII.GetBytes(value));
        void Object(int id, string value)
        {
            offsets.Add(output.Position);
            Write(id + " 0 obj\n" + value + "\nendobj\n");
        }
        var pageWidth = (width * .75).ToString("0.###", CultureInfo.InvariantCulture);
        var pageHeight = (height * .75).ToString("0.###", CultureInfo.InvariantCulture);
        Write("%PDF-1.4\n");
        Object(1, "<< /Type /Catalog /Pages 2 0 R >>");
        Object(2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        Object(3, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {pageWidth} {pageHeight}] /Resources << /XObject << /Board 4 0 R >> >> /Contents 5 0 R >>");
        offsets.Add(output.Position);
        Write($"4 0 obj\n<< /Type /XObject /Subtype /Image /Width {width} /Height {height} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {image.Length} >>\nstream\n");
        output.Write(image);
        Write("\nendstream\nendobj\n");
        var commands = $"q {pageWidth} 0 0 {pageHeight} 0 0 cm /Board Do Q\n";
        Object(5, $"<< /Length {commands.Length} >>\nstream\n{commands}endstream");
        var xref = output.Position;
        Write("xref\n0 6\n0000000000 65535 f \n");
        foreach (var offset in offsets.Skip(1))
            Write(offset.ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n \n");
        Write($"trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
    }
}
