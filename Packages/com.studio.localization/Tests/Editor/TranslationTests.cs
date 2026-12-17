using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.Localization.Tests
{
    public sealed class TranslationTests
    {
        private static TranslationSet Sample()
        {
            var set = new TranslationSet("ui");
            set.AddLanguage("en");
            set.AddLanguage("es");
            set.AddKey("play");
            set.AddKey("quit");
            set.AddKey("options");
            set.Set("en", "play", "Play");
            set.Set("en", "quit", "Quit");
            set.Set("en", "options", "Options");
            set.Set("es", "play", "Jugar");
            set.Set("es", "quit", "   ");
            return set;
        }

        [Test]
        public void Status_CountsTranslatedMissingAndEmpty()
        {
            var statuses = TranslationAnalyzer.GetStatus(new[] { Sample() });

            var en = statuses.Single(s => s.Code == "en");
            var es = statuses.Single(s => s.Code == "es");
            Assert.AreEqual(3, en.Translated);
            Assert.IsTrue(en.IsComplete);
            Assert.AreEqual(100f, en.Percent, 0.001f);
            Assert.AreEqual(1, es.Translated);
            Assert.AreEqual(1, es.Empty);
            Assert.AreEqual(1, es.Missing);
            Assert.AreEqual(100f / 3f, es.Percent, 0.01f);
            Assert.IsFalse(es.IsComplete);
        }

        [Test]
        public void Status_AddsUpAcrossTables()
        {
            var second = new TranslationSet("items");
            second.Set("es", "sword", "Espada");
            second.Set("es", "shield", "Escudo");

            var es = TranslationAnalyzer.GetStatus(new[] { Sample(), second }).Single(s => s.Code == "es");

            Assert.AreEqual(5, es.Total);
            Assert.AreEqual(3, es.Translated);
        }

        [Test]
        public void Status_OfNoTablesIsEmpty()
        {
            Assert.AreEqual(0, TranslationAnalyzer.GetStatus(null).Count);
            Assert.AreEqual(100f, new LanguageStatus("fr").Percent);
        }

        [Test]
        public void Problems_ListsMissingAndEmptyAndCanFilterByLanguage()
        {
            var all = TranslationAnalyzer.FindProblems(new[] { Sample() });
            var onlyEs = TranslationAnalyzer.FindProblems(new[] { Sample() }, "ES");
            var onlyEn = TranslationAnalyzer.FindProblems(new[] { Sample() }, "en");

            Assert.AreEqual(2, all.Count);
            Assert.AreEqual(2, onlyEs.Count);
            Assert.AreEqual(0, onlyEn.Count);
            Assert.AreEqual(TranslationProblemKind.Empty, onlyEs.Single(p => p.Key == "quit").Kind);
            Assert.AreEqual(TranslationProblemKind.Missing, onlyEs.Single(p => p.Key == "options").Kind);
        }

        [Test]
        public void Set_IgnoresDuplicatesAndLanguageCase()
        {
            var set = new TranslationSet("t");
            set.AddKey("a");
            set.AddKey("a");
            set.AddLanguage("es");
            set.AddLanguage("ES");

            Assert.AreEqual(1, set.Keys.Count);
            Assert.AreEqual(1, set.Languages.Count);
            Assert.IsTrue(set.HasLanguage("es"));
        }

        [Test]
        public void KeyFilter_RequiresEveryWordInTheKeyOrAnyText()
        {
            var texts = new[] { "Play", "Jugar" };

            Assert.IsTrue(KeyFilter.Matches(string.Empty, "play_button", texts));
            Assert.IsTrue(KeyFilter.Matches("PLAY", "menu.start", texts));
            Assert.IsTrue(KeyFilter.Matches("menu jugar", "menu.start", texts));
            Assert.IsFalse(KeyFilter.Matches("menu quit", "menu.start", texts));
            Assert.IsFalse(KeyFilter.Matches("x", "menu.start", null));
        }
    }
}
