using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Markdig.Extensions.Tables;
using Xunit;

namespace WindowsDock.Tests;

public sealed class ChatFormattingTests
{
    [Fact]
    public void TablesAreStructuredAndDoNotBecomeExportedCode()
    {
        const string text = "| Item | Amount | Note |\n| --- | ---: | --- |\n| **Storage** | $49 | A \\| B |\n| `cache_key` | $10 | More |";
        var table = Assert.IsType<Table>(Assert.Single(ChatMarkdown.Parse(text)));
        Assert.Equal(TableColumnAlign.Right, table.ColumnDefinitions[1].Alignment);
        Assert.Equal(3, table.Count);
        Assert.Equal("A | B", ChatMarkdown.PlainText(((ParagraphBlock)((TableCell)((TableRow)table[1])[2])[0]).Inline));
        Assert.DoesNotContain(ChatMarkdown.Blocks(text), block => block.Kind == MdKind.Code);
    }

    [Fact]
    public void ListsRetainNestingContinuationsAndStartingNumber()
    {
        var parsed = ChatMarkdown.Parse("3. First item\n   continues here\n   - Nested **detail**\n4. Second item");
        var list = Assert.IsType<ListBlock>(Assert.Single(parsed));
        Assert.Equal("3", list.OrderedStart);
        var first = Assert.IsType<ListItemBlock>(list[0]);
        Assert.IsType<ListBlock>(first[1]);
        Assert.Contains("continues here", ChatMarkdown.PlainText(((ParagraphBlock)first[0]).Inline));
    }

    [Fact]
    public void EscapesNestedEmphasisCodeAndEntitiesKeepTheirMeaning()
    {
        var spans = ChatMarkdown.Spans("\\*literal\\* **bold and *italic*** `snake_case` &amp; ~~removed~~");
        Assert.StartsWith("*literal* ", string.Concat(spans.Select(span => span.Text)));
        Assert.DoesNotContain(spans.Take(2), span => span.Italic || span.Bold);
        Assert.Contains(spans, span => span.Text == "italic" && span.Bold && span.Italic);
        Assert.Contains(spans, span => span.Text == "snake_case" && span.Code);
        Assert.Contains(spans, span => span.Text.Contains('&'));
        Assert.Contains(spans, span => span.Strike && span.Text == "removed");
    }

    [Fact]
    public void FencesPreserveDiagramWhitespaceAndNamedFileContents()
    {
        var code = Assert.Single(ChatMarkdown.Blocks("~~~text filename=diagram.txt\n   Root\n   ├── A\n   └── B\n~~~"), block => block.Kind == MdKind.Code);
        Assert.Equal("   Root\n   ├── A\n   └── B", code.Text);
        Assert.Equal("diagram.txt", ChatMarkdown.NamedFile(code.Label));
    }

    [Theory]
    [InlineData("file:///C:/Windows")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://user:secret@example.com")]
    public void UnsafeLinksStayUnclickable(string address)
    {
        Assert.Null(ChatMarkdown.WebLink(address));
        Assert.DoesNotContain(ChatMarkdown.Spans($"[Open]({address})"), span => span.Link != null);
    }

    [Fact]
    public void StreamingCodeIsVisibleButToolProtocolsAreNot()
    {
        Assert.False(ChatMarkdown.IsControlPreview("```python\nprint('hello')"));
        Assert.False(ChatMarkdown.IsControlPreview("## Findings\n\nA reply"));
        Assert.True(ChatMarkdown.IsControlPreview("{\"dock\":\"read\"}"));
        Assert.True(ChatMarkdown.IsControlPreview("```json\n{\"dock\":\"apply\"}"));
        Assert.True(ChatMarkdown.IsControlPreview("```"));
    }

    [Fact]
    public void StreamingKeepsCompletedNativeBlocksAndPreservesCodeCopy()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                string? copied = null;
                var view = new ChatReplyView(new System.Windows.Media.FontFamily("Segoe UI"), System.Windows.Media.Brushes.White,
                    System.Windows.Media.Brushes.Gray, System.Windows.Media.Brushes.DarkGray, System.Windows.Media.Brushes.Black,
                    (label, action) => { var button = new System.Windows.Controls.Button { Content = label }; button.Click += (_, _) => action(); return button; }, _ => { }, text => copied = text);
                view.Text = "A completed paragraph.\n\nWorking";
                var first = view.Document.Blocks.FirstBlock;
                view.Text = "A completed paragraph.\n\nWorking on **this**.\n\n```text\n  Root\n  └── child\n```";
                Assert.Same(first, view.Document.Blocks.FirstBlock);
                Assert.Equal(3, view.Document.Blocks.Count);
                var code = Assert.IsType<System.Windows.Documents.BlockUIContainer>(view.Document.Blocks.LastBlock);
                var border = Assert.IsType<System.Windows.Controls.Border>(code.Child);
                var panel = Assert.IsType<System.Windows.Controls.StackPanel>(border.Child);
                var contents = Assert.IsType<System.Windows.Controls.TextBox>(panel.Children[1]);
                Assert.Equal("  Root\n  └── child", contents.Text);
                var header = Assert.IsType<System.Windows.Controls.DockPanel>(panel.Children[0]);
                var copy = Assert.Single(header.Children.OfType<System.Windows.Controls.Button>());
                copy.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                Assert.Equal(contents.Text, copied);
            }
            catch (Exception error) { failure = error; }
        });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); Assert.True(thread.Join(15000));
        if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
