using Markdig;
using Markdig.Extensions.EmphasisExtras;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace WindowsDock;

internal enum MdKind { Paragraph, Heading, Code, Bullet, Number, Quote, Rule, Table }
internal sealed record MdBlock(MdKind Kind, string Text, int Level = 0, string Label = "");
internal sealed record MdSpan(string Text, bool Bold = false, bool Italic = false, bool Code = false, string? Link = null, bool Strike = false);

internal static class ChatMarkdown
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .DisableHtml().UsePipeTables(new PipeTableOptions { UseGfmRules = true })
        .UseTaskLists().UseEmphasisExtras(EmphasisExtraOptions.Strikethrough).UseAutoLinks().Build();
    internal static MarkdownDocument Parse(string text) => Markdown.Parse(text, Pipeline);

    internal static List<MdBlock> Blocks(string text) => Parse(text).Descendants().OfType<LeafBlock>().Select(block => block switch
    {
        CodeBlock code => new MdBlock(MdKind.Code, code.Lines.ToString(), 0, CodeLabel(code)),
        HeadingBlock heading => new(MdKind.Heading, PlainText(heading.Inline), heading.Level),
        ThematicBreakBlock => new(MdKind.Rule, ""),
        _ => new MdBlock(MdKind.Paragraph, Source(text, block))
    }).ToList();

    internal static string CodeLabel(CodeBlock code) => code is FencedCodeBlock fence ?
        string.Join(" ", new[] { fence.Info, fence.Arguments }.Where(part => !string.IsNullOrWhiteSpace(part))) : "";

    internal static string Source(string text, MarkdownObject node) => node.Span.Start >= 0 && node.Span.End < text.Length
        ? text.Substring(node.Span.Start, node.Span.Length) : "";

    internal static List<MdSpan> Spans(string text)
    {
        var spans = new List<MdSpan>();
        foreach (var paragraph in Parse(text).OfType<ParagraphBlock>()) Read(paragraph.Inline, false, false, false, null);
        return spans;
        void Read(ContainerInline? parent, bool bold, bool italic, bool strike, string? link)
        {
            if (parent == null) return;
            foreach (var inline in parent)
                switch (inline)
                {
                    case LiteralInline literal: spans.Add(new(literal.Content.ToString(), bold, italic, Link: link, Strike: strike)); break;
                    case CodeInline code: spans.Add(new(code.Content, bold, italic, true, link, strike)); break;
                    case HtmlEntityInline entity: spans.Add(new(entity.Transcoded.ToString(), bold, italic, Link: link, Strike: strike)); break;
                    case LineBreakInline line: spans.Add(new(line.IsHard ? "\n" : " ", bold, italic, Link: link, Strike: strike)); break;
                    case EmphasisInline emphasis:
                        Read(emphasis, bold || emphasis.DelimiterChar != '~' && emphasis.DelimiterCount >= 2,
                            italic || emphasis.DelimiterChar != '~' && emphasis.DelimiterCount == 1,
                            strike || emphasis.DelimiterChar == '~', link); break;
                    case LinkInline target: Read(target, bold, italic, strike, WebLink(target.Url ?? "")); break;
                    case AutolinkInline target: spans.Add(new(target.Url, bold, italic, Link: WebLink(target.Url), Strike: strike)); break;
                    case ContainerInline container: Read(container, bold, italic, strike, link); break;
                }
        }
    }

    internal static string PlainText(ContainerInline? inline) => inline == null ? "" : string.Concat(inline.Select(item => item switch
    {
        LiteralInline literal => literal.Content.ToString(), CodeInline code => code.Content,
        HtmlEntityInline entity => entity.Transcoded.ToString(), LineBreakInline => " ",
        AutolinkInline link => link.Url, ContainerInline container => PlainText(container), _ => ""
    }));

    internal static bool IsControlPreview(string text)
    {
        var start = text.AsSpan().TrimStart();
        if (start.IsEmpty) return false;
        if (start[0] == '{') return true;
        if (start is "`" or "``") return true;
        if (!start.StartsWith("```") && !start.StartsWith("~~~")) return false;
        var line = start.IndexOf('\n');
        if (line < 0) return true;
        var language = start[3..line].Trim();
        return (language.IsEmpty || language.Equals("json", StringComparison.OrdinalIgnoreCase)) && start[(line + 1)..].TrimStart().StartsWith("{");
    }

    internal static string? WebLink(string target) =>
        Uri.TryCreate(target, UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http" && uri.UserInfo.Length == 0
            ? uri.AbsoluteUri : null;
    internal static string? NamedFile(string label)
    {
        var marker = label.IndexOf("filename=", StringComparison.OrdinalIgnoreCase);
        if (marker < 0) return null;
        var name = label[(marker + 9)..].Trim().Trim('"');
        return DockChats.IsLeaf(name) ? name : null;
    }
    internal static string SuggestedName(string label, int turn, int block)
    {
        if (NamedFile(label) is { } name) return name;
        var extension = label.Split(' ', 2)[0].ToLowerInvariant() switch
        {
            "bash" or "sh" => "sh", "cs" or "csharp" => "cs", "css" => "css", "html" => "html",
            "javascript" or "js" => "js", "json" => "json", "markdown" or "md" => "md", "python" or "py" => "py",
            "sql" => "sql", "ts" or "typescript" => "ts", "xml" => "xml", "yaml" or "yml" => "yaml", _ => "txt"
        };
        return $"reply-{turn}-file-{block}.{extension}";
    }
}
