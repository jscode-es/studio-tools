using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Tests
{
    public sealed class MarkdownInlineTests
    {
        private const string Code = "#111111";
        private const string Link = "#222222";

        [Test]
        public void ToRichText_WrapsPlainTextInNoParse()
        {
            Assert.AreEqual("<noparse>a < b</noparse>", MarkdownInline.ToRichText("a < b", Code, Link));
        }

        [Test]
        public void ToRichText_ConvertsBoldItalicAndCode()
        {
            Assert.AreEqual(
                "<noparse>x </noparse><b><noparse>bold</noparse></b><noparse> </noparse><i><noparse>it</noparse></i><noparse> </noparse><color=#111111><noparse>code_id</noparse></color>",
                MarkdownInline.ToRichText("x **bold** *it* `code_id`", Code, Link));
        }

        [Test]
        public void ToRichText_ColorsALinkLabel()
        {
            Assert.AreEqual(
                "<color=#222222><noparse>Docs</noparse></color>",
                MarkdownInline.ToRichText("[Docs](https://example.com)", Code, Link));
        }

        [Test]
        public void ToRichText_KeepsUnderscoresAndLoneStars()
        {
            Assert.AreEqual("<noparse>espada_de_hierro 2 * 3</noparse>", MarkdownInline.ToRichText("espada_de_hierro 2 * 3", Code, Link));
        }

        [Test]
        public void ToRichText_ReadsAnEscapedMark()
        {
            Assert.AreEqual("<noparse>*not italic*</noparse>", MarkdownInline.ToRichText("\\*not italic\\*", Code, Link));
        }

        [Test]
        public void ToPlainText_RemovesTheMarks()
        {
            Assert.AreEqual("Open the Docs now", MarkdownInline.ToPlainText("Open **the** [Docs](a.md) `now`"));
        }

        [Test]
        public void TryGetSingleLink_OnlyMatchesAWholeLink()
        {
            Assert.IsTrue(MarkdownInline.TryGetSingleLink("[Architecture](Documentation~/architecture.md)", out var label, out var target));
            Assert.AreEqual("Architecture", label);
            Assert.AreEqual("Documentation~/architecture.md", target);

            Assert.IsFalse(MarkdownInline.TryGetSingleLink("See [Architecture](a.md) now", out _, out _));
            Assert.IsFalse(MarkdownInline.TryGetSingleLink("plain", out _, out _));
        }
    }
}
