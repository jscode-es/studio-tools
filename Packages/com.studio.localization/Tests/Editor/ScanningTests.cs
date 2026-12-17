using NUnit.Framework;
using Studio.Runtime.Localization;

namespace Studio.Editor.Modules.Localization.Tests
{
    public sealed class ScanningTests
    {
        [Test]
        public void ReferenceIndex_ReadsKeyIdsAndNamesFromYaml()
        {
            var index = new ReferenceIndex();
            index.AddYaml("  m_TableEntryReference:\n    m_KeyId: 4521\n    m_Key: \n  other:\n    m_Key: 'start_game'\n    m_KeyId: 0\n");

            Assert.IsTrue(index.IsReferenced("anything", 4521));
            Assert.IsTrue(index.IsReferenced("start_game", 0));
            Assert.IsFalse(index.IsReferenced("quit", 99));
            Assert.IsFalse(index.IsReferenced(string.Empty, 0));
        }

        [Test]
        public void ReferenceIndex_ReadsStringLiteralsFromCode()
        {
            var index = new ReferenceIndex();
            index.AddCode("var s = new LocalizedString(\"UI\", \"menu.play\"); var t = \"a \\\" b\";");

            Assert.IsTrue(index.IsReferenced("menu.play", 0));
            Assert.IsTrue(index.IsReferenced("UI", 0));
            Assert.IsFalse(index.IsReferenced("menu", 0));
        }

        [Test]
        public void UxmlTextScanner_FindsHandTypedTexts()
        {
            const string uxml = "<ui:UXML xmlns:ui=\"UnityEngine.UIElements\">"
                                + "<ui:Label name=\"title\" text=\"Main menu\" />"
                                + "<ui:Button text=\"Play &amp; win\" name=\"play\"/>"
                                + "<ui:Label name=\"score\" text=\"123\" />"
                                + "<ui:Label name=\"empty\" text=\"\" />"
                                + "<ui:VisualElement name=\"box\" />"
                                + "</ui:UXML>";

            var found = UxmlTextScanner.Find(uxml);

            Assert.AreEqual(2, found.Count);
            Assert.AreEqual("title", found[0].ElementName);
            Assert.AreEqual("Main menu", found[0].Text);
            Assert.AreEqual("Button", found[1].ElementType);
            Assert.AreEqual("Play & win", found[1].Text);
        }

        [Test]
        public void LanguageMatcher_PrefersAnExactCodeThenTheSameLanguage()
        {
            var codes = new[] { "en", "es-ES", "pt-BR", "es" };

            Assert.AreEqual(3, LanguageMatcher.FindIndex(codes, "ES"));
            Assert.AreEqual(1, LanguageMatcher.FindIndex(codes, "es_es"));
            Assert.AreEqual(2, LanguageMatcher.FindIndex(codes, "pt"));
            Assert.AreEqual(-1, LanguageMatcher.FindIndex(codes, "fr"));
            Assert.AreEqual(-1, LanguageMatcher.FindIndex(codes, ""));
            Assert.AreEqual(-1, LanguageMatcher.FindIndex(null, "en"));
        }
    }
}
