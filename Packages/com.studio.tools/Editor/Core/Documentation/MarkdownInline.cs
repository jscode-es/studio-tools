using System;
using System.Text;
using System.Text.RegularExpressions;

namespace Studio.Editor.Core
{
    /// <summary>
    /// Turns the inline Markdown of a line (bold, italic, code and links) into the rich text that
    /// UI Toolkit labels understand. Text between tags is wrapped in <c>noparse</c>, so a '&lt;' in the
    /// source is shown as it is and never read as a tag.
    /// </summary>
    public static class MarkdownInline
    {
        private const string EscapableCharacters = "\\`*_{}[]()#+-.!|<>~";

        private static readonly Regex s_link = new Regex(@"\[([^\]]*)\]\(([^)]*)\)", RegexOptions.Compiled);

        /// <param name="codeColor">Color for code spans, such as <c>#E5C07B</c>.</param>
        /// <param name="linkColor">Color for link text, such as <c>#61AFEF</c>.</param>
        public static string ToRichText(string markdown, string codeColor, string linkColor)
        {
            return markdown == null ? string.Empty : Render(markdown, codeColor, linkColor);
        }

        /// <summary>The text without any Markdown marks. Used for titles and searching.</summary>
        public static string ToPlainText(string markdown)
        {
            if (string.IsNullOrEmpty(markdown))
            {
                return string.Empty;
            }

            var text = s_link.Replace(markdown, "$1");
            text = text.Replace("**", string.Empty).Replace("`", string.Empty);
            return text.Trim();
        }

        /// <summary>When the whole text is one link, returns its label and target.</summary>
        public static bool TryGetSingleLink(string markdown, out string label, out string target)
        {
            label = null;
            target = null;
            if (string.IsNullOrEmpty(markdown))
            {
                return false;
            }

            var match = s_link.Match(markdown.Trim());
            if (!match.Success || match.Index != 0 || match.Length != markdown.Trim().Length)
            {
                return false;
            }

            label = ToPlainText(match.Groups[1].Value);
            target = match.Groups[2].Value.Trim();
            return label.Length > 0 && target.Length > 0;
        }

        private static string Render(string text, string codeColor, string linkColor)
        {
            var output = new StringBuilder();
            var literal = new StringBuilder();
            var i = 0;

            while (i < text.Length)
            {
                var c = text[i];

                if (c == '\\' && i + 1 < text.Length && EscapableCharacters.IndexOf(text[i + 1]) >= 0)
                {
                    literal.Append(text[i + 1]);
                    i += 2;
                    continue;
                }

                if (c == '`')
                {
                    var end = text.IndexOf('`', i + 1);
                    if (end > i + 1)
                    {
                        Flush(output, literal);
                        output.Append("<color=").Append(codeColor).Append('>');
                        output.Append(NoParse(text.Substring(i + 1, end - i - 1)));
                        output.Append("</color>");
                        i = end + 1;
                        continue;
                    }
                }

                if (c == '*' && i + 1 < text.Length && text[i + 1] == '*')
                {
                    var end = text.IndexOf("**", i + 2, StringComparison.Ordinal);
                    if (end > i + 2)
                    {
                        Flush(output, literal);
                        output.Append("<b>");
                        output.Append(Render(text.Substring(i + 2, end - i - 2), codeColor, linkColor));
                        output.Append("</b>");
                        i = end + 2;
                        continue;
                    }
                }

                if (c == '*' && i + 1 < text.Length && text[i + 1] != '*' && !char.IsWhiteSpace(text[i + 1]))
                {
                    var end = FindItalicEnd(text, i + 1);
                    if (end > i + 1)
                    {
                        Flush(output, literal);
                        output.Append("<i>");
                        output.Append(Render(text.Substring(i + 1, end - i - 1), codeColor, linkColor));
                        output.Append("</i>");
                        i = end + 1;
                        continue;
                    }
                }

                if (c == '[')
                {
                    var match = s_link.Match(text, i);
                    if (match.Success && match.Index == i)
                    {
                        Flush(output, literal);
                        output.Append("<color=").Append(linkColor).Append('>');
                        output.Append(Render(match.Groups[1].Value, codeColor, linkColor));
                        output.Append("</color>");
                        i += match.Length;
                        continue;
                    }
                }

                literal.Append(c);
                i++;
            }

            Flush(output, literal);
            return output.ToString();
        }

        private static int FindItalicEnd(string text, int from)
        {
            for (var j = from; j < text.Length; j++)
            {
                if (text[j] == '*' && !char.IsWhiteSpace(text[j - 1]) && (j + 1 >= text.Length || text[j + 1] != '*'))
                {
                    return j;
                }
            }

            return -1;
        }

        private static void Flush(StringBuilder output, StringBuilder literal)
        {
            if (literal.Length == 0)
            {
                return;
            }

            output.Append(NoParse(literal.ToString()));
            literal.Clear();
        }

        private static string NoParse(string text)
        {
            return text.Length == 0 ? string.Empty : "<noparse>" + text + "</noparse>";
        }
    }
}
