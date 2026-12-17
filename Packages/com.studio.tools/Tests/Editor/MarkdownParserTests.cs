using System.Linq;
using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Tests
{
    public sealed class MarkdownParserTests
    {
        [Test]
        public void Parse_ReadsHeadingsAndParagraphs()
        {
            var blocks = MarkdownParser.Parse("# Title\n\nFirst line\nsecond line\n\n## Part two\n");

            Assert.AreEqual(3, blocks.Count);
            Assert.AreEqual(MarkdownBlockKind.Heading, blocks[0].Kind);
            Assert.AreEqual(1, blocks[0].Level);
            Assert.AreEqual("Title", blocks[0].Text);
            Assert.AreEqual(MarkdownBlockKind.Paragraph, blocks[1].Kind);
            Assert.AreEqual("First line second line", blocks[1].Text);
            Assert.AreEqual(2, blocks[2].Level);
        }

        [Test]
        public void Parse_KeepsAHashThatEndsAHeading()
        {
            var blocks = MarkdownParser.Parse("## Using C#\n");

            Assert.AreEqual("Using C#", blocks[0].Text);
        }

        [Test]
        public void Parse_ReadsBulletAndNumberedLists()
        {
            var blocks = MarkdownParser.Parse("- one\n  - nested\n- two\n  continued\n\n1. first\n2. second\n");

            Assert.AreEqual(5, blocks.Count);
            Assert.AreEqual(MarkdownBlockKind.Bullet, blocks[0].Kind);
            Assert.AreEqual(0, blocks[0].Level);
            Assert.AreEqual(1, blocks[1].Level);
            Assert.AreEqual("two continued", blocks[2].Text);
            Assert.AreEqual(MarkdownBlockKind.Numbered, blocks[3].Kind);
            Assert.AreEqual(1, blocks[3].Number);
            Assert.AreEqual(2, blocks[4].Number);
        }

        [Test]
        public void Parse_ReadsAFencedCodeBlockWithoutParsingItsContent()
        {
            var blocks = MarkdownParser.Parse("```csharp\n# not a heading\nvar x = 1;\n```\nafter\n");

            Assert.AreEqual(2, blocks.Count);
            Assert.AreEqual(MarkdownBlockKind.Code, blocks[0].Kind);
            Assert.AreEqual("csharp", blocks[0].Language);
            Assert.AreEqual("# not a heading\nvar x = 1;", blocks[0].Text);
            Assert.AreEqual(MarkdownBlockKind.Paragraph, blocks[1].Kind);
        }

        [Test]
        public void Parse_ReadsATable()
        {
            var blocks = MarkdownParser.Parse("| Field | Use |\n|---|---|\n| Id | The `id` |\n| Weight | A \\| B |\n");

            Assert.AreEqual(1, blocks.Count);
            Assert.AreEqual(MarkdownBlockKind.Table, blocks[0].Kind);
            CollectionAssert.AreEqual(new[] { "Field", "Use" }, blocks[0].Header.ToArray());
            Assert.AreEqual(2, blocks[0].Rows.Count);
            Assert.AreEqual("The `id`", blocks[0].Rows[0][1]);
            Assert.AreEqual("A | B", blocks[0].Rows[1][1]);
        }

        [Test]
        public void Parse_ReadsAnImageOnItsOwnLine()
        {
            var blocks = MarkdownParser.Parse("![The window](Documentation~/images/window.png \"A title\")\n");

            Assert.AreEqual(1, blocks.Count);
            Assert.AreEqual(MarkdownBlockKind.Image, blocks[0].Kind);
            Assert.AreEqual("The window", blocks[0].Alt);
            Assert.AreEqual("Documentation~/images/window.png", blocks[0].Path);
        }

        [Test]
        public void Parse_ReadsQuotesAndRules()
        {
            var blocks = MarkdownParser.Parse("> **Note**\n> be careful\n\n---\n");

            Assert.AreEqual(2, blocks.Count);
            Assert.AreEqual(MarkdownBlockKind.Quote, blocks[0].Kind);
            Assert.AreEqual("**Note** be careful", blocks[0].Text);
            Assert.AreEqual(MarkdownBlockKind.Rule, blocks[1].Kind);
        }

        [Test]
        public void Parse_SkipsHtmlComments()
        {
            var blocks = MarkdownParser.Parse("<!-- hidden\nstill hidden -->\nVisible\n");

            Assert.AreEqual(1, blocks.Count);
            Assert.AreEqual("Visible", blocks[0].Text);
        }

        [Test]
        public void Parse_AnEmptyDocumentHasNoBlocks()
        {
            Assert.AreEqual(0, MarkdownParser.Parse(null).Count);
            Assert.AreEqual(0, MarkdownParser.Parse("  \n\n").Count);
        }

        [Test]
        public void FirstHeading_ReturnsTheFirstLevelOneHeading()
        {
            var blocks = MarkdownParser.Parse("## Not this\n# This one\n# Not this either\n");

            Assert.AreEqual("This one", MarkdownParser.FirstHeading(blocks));
            Assert.IsNull(MarkdownParser.FirstHeading(MarkdownParser.Parse("text only")));
        }
    }
}
