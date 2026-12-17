using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Studio.Editor.Core
{
    /// <summary>
    /// Splits a Markdown document into <see cref="MarkdownBlock"/>s. It understands what the Studio
    /// documentation uses: headings, paragraphs, bullet and numbered lists, fenced code, quotes, tables,
    /// images on their own line and horizontal rules. Everything else is read as a paragraph.
    /// </summary>
    public static class MarkdownParser
    {
        private static readonly Regex s_heading = new Regex(@"^(#{1,6})\s+(.*?)(\s+#+)?\s*$", RegexOptions.Compiled);
        private static readonly Regex s_bullet = new Regex(@"^(\s*)[-*+]\s+(.*)$", RegexOptions.Compiled);
        private static readonly Regex s_numbered = new Regex(@"^(\s*)(\d+)[.)]\s+(.*)$", RegexOptions.Compiled);
        private static readonly Regex s_image = new Regex(@"^!\[(.*?)\]\((.*?)\)\s*$", RegexOptions.Compiled);
        private static readonly Regex s_rule = new Regex(@"^\s{0,3}([-*_])(\s*\1){2,}\s*$", RegexOptions.Compiled);
        private static readonly Regex s_tableSeparator = new Regex(@"^\s*\|?\s*:?-{2,}:?\s*(\|\s*:?-{2,}:?\s*)*\|?\s*$", RegexOptions.Compiled);

        public static IReadOnlyList<MarkdownBlock> Parse(string markdown)
        {
            var blocks = new List<MarkdownBlock>();
            if (string.IsNullOrEmpty(markdown))
            {
                return blocks;
            }

            var lines = markdown.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            var i = 0;
            while (i < lines.Length)
            {
                var line = lines[i];
                var trimmed = line.Trim();

                if (trimmed.Length == 0)
                {
                    i++;
                    continue;
                }

                if (trimmed.StartsWith("<!--", StringComparison.Ordinal))
                {
                    while (i < lines.Length && !lines[i].Contains("-->"))
                    {
                        i++;
                    }

                    i++;
                    continue;
                }

                if (trimmed.StartsWith("```", StringComparison.Ordinal) || trimmed.StartsWith("~~~", StringComparison.Ordinal))
                {
                    i = ParseCode(lines, i, blocks);
                    continue;
                }

                var heading = s_heading.Match(trimmed);
                if (heading.Success)
                {
                    blocks.Add(new MarkdownBlock(MarkdownBlockKind.Heading)
                    {
                        Level = heading.Groups[1].Length,
                        Text = heading.Groups[2].Value
                    });
                    i++;
                    continue;
                }

                if (s_rule.IsMatch(line) && !s_bullet.IsMatch(line))
                {
                    blocks.Add(new MarkdownBlock(MarkdownBlockKind.Rule));
                    i++;
                    continue;
                }

                var image = s_image.Match(trimmed);
                if (image.Success)
                {
                    blocks.Add(new MarkdownBlock(MarkdownBlockKind.Image)
                    {
                        Alt = image.Groups[1].Value,
                        Path = StripTitle(image.Groups[2].Value)
                    });
                    i++;
                    continue;
                }

                if (trimmed.StartsWith("|", StringComparison.Ordinal) && i + 1 < lines.Length && s_tableSeparator.IsMatch(lines[i + 1]))
                {
                    i = ParseTable(lines, i, blocks);
                    continue;
                }

                if (trimmed.StartsWith(">", StringComparison.Ordinal))
                {
                    i = ParseQuote(lines, i, blocks);
                    continue;
                }

                var bullet = s_bullet.Match(line);
                if (bullet.Success)
                {
                    i = ParseListItem(lines, i, bullet.Groups[1].Value, bullet.Groups[2].Value, 0, MarkdownBlockKind.Bullet, blocks);
                    continue;
                }

                var numbered = s_numbered.Match(line);
                if (numbered.Success)
                {
                    int.TryParse(numbered.Groups[2].Value, out var number);
                    i = ParseListItem(lines, i, numbered.Groups[1].Value, numbered.Groups[3].Value, number, MarkdownBlockKind.Numbered, blocks);
                    continue;
                }

                i = ParseParagraph(lines, i, blocks);
            }

            return blocks;
        }

        /// <summary>Text of the first level-1 heading, or null when the document has none.</summary>
        public static string FirstHeading(IReadOnlyList<MarkdownBlock> blocks)
        {
            for (var i = 0; i < blocks.Count; i++)
            {
                if (blocks[i].Kind == MarkdownBlockKind.Heading && blocks[i].Level == 1)
                {
                    return blocks[i].Text;
                }
            }

            return null;
        }

        private static int ParseCode(string[] lines, int start, List<MarkdownBlock> blocks)
        {
            var opening = lines[start].Trim();
            var fence = opening.Substring(0, 3);
            var language = opening.Substring(3).Trim();
            var body = new List<string>();
            var i = start + 1;
            while (i < lines.Length && !lines[i].Trim().StartsWith(fence, StringComparison.Ordinal))
            {
                body.Add(lines[i]);
                i++;
            }

            blocks.Add(new MarkdownBlock(MarkdownBlockKind.Code)
            {
                Language = language,
                Text = string.Join("\n", body)
            });
            return i + 1;
        }

        private static int ParseTable(string[] lines, int start, List<MarkdownBlock> blocks)
        {
            var header = SplitRow(lines[start]);
            var rows = new List<IReadOnlyList<string>>();
            var i = start + 2;
            while (i < lines.Length && lines[i].Trim().StartsWith("|", StringComparison.Ordinal))
            {
                rows.Add(SplitRow(lines[i]));
                i++;
            }

            blocks.Add(new MarkdownBlock(MarkdownBlockKind.Table) { Header = header, Rows = rows });
            return i;
        }

        private static IReadOnlyList<string> SplitRow(string line)
        {
            var text = line.Trim();
            if (text.StartsWith("|", StringComparison.Ordinal))
            {
                text = text.Substring(1);
            }

            if (text.EndsWith("|", StringComparison.Ordinal) && !text.EndsWith("\\|", StringComparison.Ordinal))
            {
                text = text.Substring(0, text.Length - 1);
            }

            var cells = new List<string>();
            var current = new System.Text.StringBuilder();
            for (var i = 0; i < text.Length; i++)
            {
                if (text[i] == '\\' && i + 1 < text.Length && text[i + 1] == '|')
                {
                    current.Append('|');
                    i++;
                }
                else if (text[i] == '|')
                {
                    cells.Add(current.ToString().Trim());
                    current.Clear();
                }
                else
                {
                    current.Append(text[i]);
                }
            }

            cells.Add(current.ToString().Trim());
            return cells;
        }

        private static int ParseQuote(string[] lines, int start, List<MarkdownBlock> blocks)
        {
            var parts = new List<string>();
            var i = start;
            while (i < lines.Length && lines[i].Trim().StartsWith(">", StringComparison.Ordinal))
            {
                var content = lines[i].Trim().Substring(1).Trim();
                if (content.Length > 0)
                {
                    parts.Add(content);
                }

                i++;
            }

            blocks.Add(new MarkdownBlock(MarkdownBlockKind.Quote) { Text = string.Join(" ", parts) });
            return i;
        }

        private static int ParseListItem(string[] lines, int start, string indent, string text, int number, MarkdownBlockKind kind, List<MarkdownBlock> blocks)
        {
            var parts = new List<string> { text.Trim() };
            var i = start + 1;
            while (i < lines.Length)
            {
                var next = lines[i];
                var nextTrimmed = next.Trim();
                var isContinuation = nextTrimmed.Length > 0
                    && next.Length > 0
                    && char.IsWhiteSpace(next[0])
                    && !s_bullet.IsMatch(next)
                    && !s_numbered.IsMatch(next)
                    && !nextTrimmed.StartsWith("```", StringComparison.Ordinal);
                if (!isContinuation)
                {
                    break;
                }

                parts.Add(nextTrimmed);
                i++;
            }

            blocks.Add(new MarkdownBlock(kind)
            {
                Level = IndentLevel(indent),
                Number = number,
                Text = string.Join(" ", parts)
            });
            return i;
        }

        private static int ParseParagraph(string[] lines, int start, List<MarkdownBlock> blocks)
        {
            var parts = new List<string>();
            var i = start;
            while (i < lines.Length)
            {
                var line = lines[i];
                var trimmed = line.Trim();
                if (trimmed.Length == 0 || (i > start && StartsBlock(lines, i)))
                {
                    break;
                }

                parts.Add(trimmed);
                i++;
            }

            blocks.Add(new MarkdownBlock(MarkdownBlockKind.Paragraph) { Text = string.Join(" ", parts) });
            return i;
        }

        private static bool StartsBlock(string[] lines, int index)
        {
            var line = lines[index];
            var trimmed = line.Trim();
            return s_heading.IsMatch(trimmed)
                || s_bullet.IsMatch(line)
                || s_numbered.IsMatch(line)
                || s_image.IsMatch(trimmed)
                || trimmed.StartsWith("```", StringComparison.Ordinal)
                || trimmed.StartsWith("~~~", StringComparison.Ordinal)
                || trimmed.StartsWith(">", StringComparison.Ordinal)
                || trimmed.StartsWith("<!--", StringComparison.Ordinal)
                || (trimmed.StartsWith("|", StringComparison.Ordinal) && index + 1 < lines.Length && s_tableSeparator.IsMatch(lines[index + 1]));
        }

        private static int IndentLevel(string indent)
        {
            var width = 0;
            foreach (var c in indent)
            {
                width += c == '\t' ? 4 : 1;
            }

            return width / 2;
        }

        private static string StripTitle(string target)
        {
            var text = target.Trim();
            var quote = text.IndexOf(" \"", StringComparison.Ordinal);
            return quote > 0 ? text.Substring(0, quote).Trim() : text;
        }
    }
}
