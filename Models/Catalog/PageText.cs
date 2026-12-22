using System.Net;
using System.Text.RegularExpressions;

namespace GamexBusinessPage.Models.Catalog;

/// <summary>
/// The text of a service or transport page, as typed in the admin panel. A small
/// part of Markdown: a blank line starts a paragraph, "## " a heading, "- " a list
/// item, and [text](/address) links to another page of this site.
/// </summary>
public static partial class PageText
{
    /// <summary>
    /// Splits the text at its headings. Whatever precedes the first one is the
    /// first section, with no heading: the lead of the page.
    /// </summary>
    public static IReadOnlyList<PageTextSection> Parse(string? text)
    {
        var sections = new List<PageTextSection>();
        var blocks = new List<PageTextBlock>();
        var paragraph = new List<string>();
        var items = new List<string>();
        string? heading = null;

        foreach (var rawLine in (text ?? string.Empty).ReplaceLineEndings("\n").Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                EndSection();
                heading = line[3..].Trim();
            }
            else if (line.StartsWith("- ", StringComparison.Ordinal))
            {
                EndParagraph();
                items.Add(line[2..].Trim());
            }
            else if (line.Length == 0)
            {
                EndBlock();
            }
            else
            {
                EndList();
                paragraph.Add(line);
            }
        }

        EndSection();
        return sections;

        void EndParagraph()
        {
            if (paragraph.Count > 0)
            {
                blocks.Add(new PageTextBlock(false, [string.Join(' ', paragraph)]));
                paragraph.Clear();
            }
        }

        void EndList()
        {
            if (items.Count > 0)
            {
                blocks.Add(new PageTextBlock(true, [.. items]));
                items.Clear();
            }
        }

        void EndBlock()
        {
            EndParagraph();
            EndList();
        }

        void EndSection()
        {
            EndBlock();
            if (heading is not null || blocks.Count > 0)
            {
                sections.Add(new PageTextSection(heading, [.. blocks]));
                blocks.Clear();
            }
        }
    }

    /// <summary>A paragraph or list item as HTML. Everything but the links is encoded.</summary>
    public static string ToHtml(string line) =>
        LinkPattern().Replace(WebUtility.HtmlEncode(line), "<a href=\"$2\">$1</a>");

    /// <summary>Paragraphs and lists as HTML.</summary>
    public static string ToHtml(IEnumerable<PageTextBlock> blocks, string? paragraphClass = null)
    {
        var paragraph = paragraphClass is null ? "<p>" : $"<p class=\"{paragraphClass}\">";
        return string.Concat(blocks.Select(block => block.IsList
            ? "<ul class=\"tick-list\">" + string.Concat(block.Lines.Select(line => $"<li>{ToHtml(line)}</li>")) + "</ul>"
            : paragraph + ToHtml(block.Lines[0]) + "</p>"));
    }

    /// <summary>The text as standalone Markdown, with full addresses in the links.</summary>
    public static string ToMarkdown(string text, string baseUrl) =>
        LinkPattern().Replace(text.ReplaceLineEndings("\n").Trim(), $"[$1]({baseUrl}$2)");

    /// <summary>Roughly how many lines a section takes in a card half as wide as the page.</summary>
    public static int EstimateLines(PageTextSection section) =>
        section.Blocks.Sum(block => block.Lines.Sum(line => 1 + LinkPattern().Replace(line, "$1").Length / 65)) + section.Blocks.Count / 2;

    // Only addresses on this site: a single slash and no quotes, spaces or brackets.
    [GeneratedRegex(@"\[([^\[\]]+)\]\((/(?![/\\])[^\s()<>""'\\]*)\)")]
    private static partial Regex LinkPattern();
}

public sealed record PageTextSection(string? Heading, IReadOnlyList<PageTextBlock> Blocks);

/// <summary>A paragraph (one line) or a list (one line per item).</summary>
public sealed record PageTextBlock(bool IsList, IReadOnlyList<string> Lines);
