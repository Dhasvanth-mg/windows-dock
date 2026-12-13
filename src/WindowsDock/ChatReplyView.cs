using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Markdig.Extensions.Tables;
using Markdig.Extensions.TaskLists;
using Markdig.Syntax.Inlines;
using Md = Markdig.Syntax;
using MdTable = Markdig.Extensions.Tables.Table;

namespace WindowsDock;

internal sealed class ChatReplyView : RichTextBox
{
    private readonly Brush ink, secondary, rule, fill;
    private readonly Func<string, Action, Button> button;
    private readonly Action<string> open, copy;
    private readonly Action<string, string>? save;
    private readonly int turn;
    private readonly List<(string Source, Block Block)> rendered = [];
    private string markdown = "";
    internal string Text { get => markdown; set => SetMarkdown(value); }

    internal ChatReplyView(FontFamily font, Brush ink, Brush secondary, Brush rule, Brush fill,
        Func<string, Action, Button> button, Action<string> open, Action<string> copy, int turn = 0, Action<string, string>? save = null)
    {
        this.ink = ink; this.secondary = secondary; this.rule = rule; this.fill = fill;
        this.button = button; this.open = open; this.copy = copy; this.turn = turn; this.save = save;
        FontFamily = font; FontSize = 14.5; Foreground = ink;
        Document = NewDocument(); IsReadOnly = true; IsDocumentEnabled = true; IsUndoEnabled = false;
        BorderThickness = new Thickness(0); Padding = new Thickness(0); Background = Brushes.Transparent;
        VerticalScrollBarVisibility = HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        SelectionBrush = secondary; MaxWidth = 760;
        AutomationProperties.SetName(this, "Assistant reply");
    }

    private FlowDocument NewDocument() => new() { PagePadding = new Thickness(0), FontFamily = FontFamily,
        FontSize = FontSize, Foreground = ink, LineHeight = 22, ColumnWidth = double.PositiveInfinity };

    internal void SetMarkdown(string text)
    {
        if (markdown == text) return;
        var parsed = ChatMarkdown.Parse(text);
        var prefix = 0;
        if (!text.Contains("\n[", StringComparison.Ordinal))
            while (prefix < rendered.Count && prefix < parsed.Count && rendered[prefix].Source == ChatMarkdown.Source(text, parsed[prefix])) prefix++;
        BeginChange();
        try
        {
            for (var index = rendered.Count - 1; index >= prefix; index--) { Document.Blocks.Remove(rendered[index].Block); rendered.RemoveAt(index); }
            var code = parsed.Take(prefix).Sum(block => block is Md.CodeBlock ? 1 : block is Md.ContainerBlock container ? Md.MarkdownObjectExtensions.Descendants(container).OfType<Md.CodeBlock>().Count() : 0);
            for (var index = prefix; index < parsed.Count; index++)
            {
                var block = RenderBlock(parsed[index], ref code, 0);
                if (index == 0) block.Margin = new Thickness(block.Margin.Left, 0, block.Margin.Right, block.Margin.Bottom);
                Document.Blocks.Add(block); rendered.Add((ChatMarkdown.Source(text, parsed[index]), block));
            }
            markdown = text;
        }
        finally { EndChange(); }
    }

    private Block RenderBlock(Md.Block block, ref int code, int depth)
    {
        switch (block)
        {
            case Md.HeadingBlock heading:
                var title = Paragraph(heading.Inline);
                title.FontSize = heading.Level switch { 1 => 23, 2 => 19, 3 => 16.5, _ => 15 };
                title.LineHeight = title.FontSize * 1.35; title.FontWeight = FontWeights.SemiBold;
                title.Margin = new Thickness(0, 23, 0, 10); return title;
            case Md.ParagraphBlock paragraph: return Paragraph(paragraph.Inline);
            case Md.CodeBlock source: return Code(source, ++code);
            case MdTable table: return Table(table);
            case Md.ListBlock list:
                var result = new System.Windows.Documents.List { MarkerStyle = list.IsOrdered ? TextMarkerStyle.Decimal : depth % 2 == 0 ? TextMarkerStyle.Disc : TextMarkerStyle.Circle,
                    MarkerOffset = 5, Padding = new Thickness(0), Margin = new Thickness(22, 2, 0, 14),
                    StartIndex = int.TryParse(list.OrderedStart, out var start) ? Math.Max(1, start) : 1 };
                foreach (var sourceItem in list.OfType<Md.ListItemBlock>())
                {
                    var item = new ListItem { Margin = new Thickness(0, 0, 0, list.IsLoose ? 7 : 4) };
                    foreach (var child in sourceItem)
                    {
                        var content = RenderBlock(child, ref code, depth + 1);
                        content.Margin = child is Md.ListBlock ? new Thickness(18, 5, 0, 0) : new Thickness(0);
                        item.Blocks.Add(content);
                    }
                    result.ListItems.Add(item);
                }
                return result;
            case Md.QuoteBlock quote:
                var quoted = new Section { BorderBrush = rule, BorderThickness = new Thickness(3, 0, 0, 0),
                    Padding = new Thickness(14, 2, 0, 2), Margin = new Thickness(0, 6, 0, 16), Foreground = secondary };
                foreach (var child in quote) quoted.Blocks.Add(RenderBlock(child, ref code, depth));
                if (quoted.Blocks.LastBlock is { } last) last.Margin = new Thickness(0);
                return quoted;
            case Md.ThematicBreakBlock:
                return new Paragraph { BorderBrush = rule, BorderThickness = new Thickness(0, 0, 0, 1), FontSize = 1,
                    LineHeight = 1, Margin = new Thickness(0, 12, 0, 18) };
            default:
                var section = new Section();
                if (block is Md.ContainerBlock container)
                    foreach (var child in container) section.Blocks.Add(RenderBlock(child, ref code, depth));
                else if (block is Md.LeafBlock leaf) section.Blocks.Add(new Paragraph(new Run(leaf.Lines.ToString())));
                return section;
        }
    }

    private Paragraph Paragraph(ContainerInline? inline)
    {
        var paragraph = new Paragraph { Margin = new Thickness(0, 0, 0, 14) };
        Inlines(paragraph.Inlines, inline); return paragraph;
    }

    private void Inlines(InlineCollection target, ContainerInline? source)
    {
        if (source == null) return;
        foreach (var inline in source)
            switch (inline)
            {
                case LiteralInline literal: target.Add(new Run(literal.Content.ToString())); break;
                case CodeInline code:
                    target.Add(new Run(code.Content) { FontFamily = new FontFamily("Consolas"), FontSize = 13, Background = fill }); break;
                case HtmlEntityInline entity: target.Add(new Run(entity.Transcoded.ToString())); break;
                case LineBreakInline line:
                    if (line.IsHard) target.Add(new LineBreak()); else target.Add(new Run(" ")); break;
                case EmphasisInline emphasis:
                    var span = new Span();
                    if (emphasis.DelimiterChar == '~') span.TextDecorations = TextDecorations.Strikethrough;
                    else if (emphasis.DelimiterCount >= 2) span.FontWeight = FontWeights.SemiBold;
                    else span.FontStyle = FontStyles.Italic;
                    Inlines(span.Inlines, emphasis); target.Add(span); break;
                case LinkInline link:
                    if (link.IsImage) { target.Add(new Run("Image: " + ChatMarkdown.PlainText(link)) { Foreground = secondary }); break; }
                    if (ChatMarkdown.WebLink(link.Url ?? "") is { } url)
                    {
                        var hyperlink = Link(url); Inlines(hyperlink.Inlines, link); target.Add(hyperlink);
                    }
                    else Inlines(target, link);
                    break;
                case AutolinkInline link:
                    if (ChatMarkdown.WebLink(link.Url) is { } address) { var hyperlink = Link(address); hyperlink.Inlines.Add(new Run(link.Url)); target.Add(hyperlink); }
                    else target.Add(new Run(link.Url));
                    break;
                case TaskList task: target.Add(new Run(task.Checked ? "☑  " : "☐  ") { Foreground = secondary }); break;
                case ContainerInline container: Inlines(target, container); break;
            }
    }

    private Hyperlink Link(string url)
    {
        var link = new Hyperlink { NavigateUri = new Uri(url), Foreground = ink, ToolTip = url };
        link.RequestNavigate += (_, args) => { args.Handled = true; open(url); };
        return link;
    }

    private Block Code(Md.CodeBlock source, int index)
    {
        var text = source.Lines.ToString(); var info = ChatMarkdown.CodeLabel(source);
        var language = info.Split(' ', 2)[0]; var name = ChatMarkdown.SuggestedName(info, turn, index);
        var header = new DockPanel { Margin = new Thickness(12, 5, 6, 3) };
        if (save != null)
        {
            var saveButton = button("Save " + name, () => save(name, text));
            saveButton.Content = "Save"; saveButton.FontSize = 11; saveButton.Padding = new Thickness(8, 4, 8, 4);
            DockPanel.SetDock(saveButton, Dock.Right); header.Children.Add(saveButton);
        }
        var copyButton = button("Copy code", () => copy(text));
        copyButton.Content = "Copy"; copyButton.FontSize = 11; copyButton.Padding = new Thickness(8, 4, 8, 4);
        DockPanel.SetDock(copyButton, Dock.Right); header.Children.Add(copyButton);
        header.Children.Add(new TextBlock { Text = ChatMarkdown.NamedFile(info) ?? (language.Length == 0 ? "Code" : language),
            FontSize = 11.5, Foreground = secondary, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
        var contents = new TextBox { Text = text, IsReadOnly = true, IsUndoEnabled = false, AcceptsReturn = true,
            FontFamily = new FontFamily("Consolas"), FontSize = 12.5, Foreground = ink, Background = Brushes.Transparent,
            BorderThickness = new Thickness(0), Padding = new Thickness(12, 6, 12, 12), TextWrapping = TextWrapping.NoWrap,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
        AutomationProperties.SetName(contents, "Code block" + (language.Length > 0 ? ", " + language : ""));
        var panel = new StackPanel { Children = { header, contents } };
        return new BlockUIContainer(new Border { Child = panel, Background = fill, BorderBrush = rule,
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8) }) { Margin = new Thickness(0, 5, 0, 18) };
    }

    private Block Table(MdTable source)
    {
        var table = new System.Windows.Documents.Table { CellSpacing = 0, Margin = new Thickness(0), FontSize = 13.5 };
        var group = new TableRowGroup(); table.RowGroups.Add(group);
        var columns = Math.Max(1, source.ColumnDefinitions.Count);
        var lengths = new double[columns]; var maximum = new int[columns];
        for (var i = 0; i < columns; i++) table.Columns.Add(new TableColumn());
        foreach (var row in source.OfType<Markdig.Extensions.Tables.TableRow>())
        {
            var renderedRow = new System.Windows.Documents.TableRow(); group.Rows.Add(renderedRow);
            for (var column = 0; column < columns; column++)
            {
                var cell = column < row.Count ? row[column] as Markdig.Extensions.Tables.TableCell : null;
                var paragraph = new Paragraph { Margin = new Thickness(0), LineHeight = 20 };
                var first = true; var label = "";
                if (cell != null) foreach (var content in cell.OfType<Md.LeafBlock>())
                {
                    if (!first) paragraph.Inlines.Add(new LineBreak()); first = false;
                    Inlines(paragraph.Inlines, content.Inline); label += ChatMarkdown.PlainText(content.Inline);
                }
                lengths[column] += Math.Min(60, label.Length); maximum[column] = Math.Max(maximum[column], label.Length);
                if (source.ColumnDefinitions[column].Alignment is { } alignment)
                    paragraph.TextAlignment = alignment switch { TableColumnAlign.Right => TextAlignment.Right, TableColumnAlign.Center => TextAlignment.Center, _ => TextAlignment.Left };
                renderedRow.Cells.Add(new System.Windows.Documents.TableCell(paragraph) { Padding = new Thickness(10, 10, 10, 10),
                    BorderBrush = rule, BorderThickness = new Thickness(0, 0, 0, 1), Background = row.IsHeader ? fill : Brushes.Transparent,
                    FontWeight = row.IsHeader ? FontWeights.SemiBold : FontWeights.Normal });
            }
        }
        var document = NewDocument(); document.FontSize = 13.5; document.Blocks.Add(table);
        var reader = new RichTextBox { Document = document, IsReadOnly = true, IsUndoEnabled = false, IsDocumentEnabled = true,
            Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0),
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        AutomationProperties.SetName(reader, "Reply table");
        var scroller = new ScrollViewer { Content = reader, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var minimum = maximum.Select(length => length <= 14 ? 76d : 108d).ToArray();
        var weights = lengths.Select(length => Math.Clamp(length / Math.Max(1, source.Count), 6, 45)).ToArray();
        void Size(double available)
        {
            var width = Math.Max(minimum.Sum(), available);
            reader.Width = width; document.PageWidth = width;
            for (var i = 0; i < columns; i++) table.Columns[i].Width = new GridLength(minimum[i] + (width - minimum.Sum()) * weights[i] / weights.Sum());
        }
        Size(minimum.Sum()); scroller.SizeChanged += (_, _) => Size(Math.Max(0, scroller.ActualWidth - 2));
        return new BlockUIContainer(scroller) { Margin = new Thickness(0, 4, 0, 18) };
    }
}
