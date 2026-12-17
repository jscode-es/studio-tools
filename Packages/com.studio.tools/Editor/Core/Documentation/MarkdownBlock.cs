using System.Collections.Generic;

namespace Studio.Editor.Core
{
    public enum MarkdownBlockKind
    {
        Heading,
        Paragraph,
        Bullet,
        Numbered,
        Code,
        Quote,
        Table,
        Image,
        Rule
    }

    /// <summary>One block of a Markdown document, already split from the source text.</summary>
    public sealed class MarkdownBlock
    {
        public MarkdownBlock(MarkdownBlockKind kind)
        {
            Kind = kind;
        }

        public MarkdownBlockKind Kind { get; }

        /// <summary>Heading depth (1 to 6) or the nesting depth of a list item (0 is the first level).</summary>
        public int Level { get; set; }

        /// <summary>Text of a heading, paragraph, list item or quote, and the source of a code block. Inline Markdown is not yet converted.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Position of a numbered list item, as written in the source.</summary>
        public int Number { get; set; }

        /// <summary>Language written after the opening fence of a code block, or an empty string.</summary>
        public string Language { get; set; } = string.Empty;

        /// <summary>Alternative text of an image.</summary>
        public string Alt { get; set; } = string.Empty;

        /// <summary>Path of an image, as written in the source (relative to the Markdown file).</summary>
        public string Path { get; set; } = string.Empty;

        public IReadOnlyList<string> Header { get; set; } = new string[0];

        public IReadOnlyList<IReadOnlyList<string>> Rows { get; set; } = new IReadOnlyList<string>[0];
    }
}
