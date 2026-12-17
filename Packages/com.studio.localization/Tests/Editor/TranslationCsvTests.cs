using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.Localization.Tests
{
    public sealed class TranslationCsvTests
    {
        private static TranslationSet Sample()
        {
            var set = new TranslationSet("ui");
            set.AddLanguage("en");
            set.AddLanguage("es");
            set.Set("en", "play", "Play");
            set.Set("en", "quit", "Quit");
            set.Set("es", "play", "Jugar");
            return set;
        }

        [Test]
        public void Export_WritesAKeyColumnAndOneColumnPerLanguage()
        {
            var text = TranslationCsv.Export(Sample(), ',');

            Assert.AreEqual("Key,en,es\r\nplay,Play,Jugar\r\nquit,Quit,\r\n", text);
        }

        [Test]
        public void ExportThenPlan_HasNothingToChange()
        {
            var set = Sample();

            var plan = TranslationCsv.Plan(set, TranslationCsv.Export(set, ';'), false);

            Assert.IsFalse(plan.HasError);
            Assert.IsFalse(plan.HasChanges);
            Assert.AreEqual(3, plan.Unchanged);
        }

        [Test]
        public void Plan_FindsChangesAndNewTexts()
        {
            var plan = TranslationCsv.Plan(Sample(), "Key,en,es\nplay,Play now,Jugar\nquit,Quit,Salir\n", false);

            Assert.AreEqual(2, plan.Changes.Count);
            var changed = plan.Changes.Single(c => c.Key == "play");
            Assert.AreEqual("en", changed.Language);
            Assert.AreEqual("Play", changed.OldText);
            Assert.AreEqual("Play now", changed.NewText);
            var added = plan.Changes.Single(c => c.Key == "quit");
            Assert.IsNull(added.OldText);
            Assert.AreEqual("Salir", added.NewText);
        }

        [Test]
        public void Plan_IgnoresEmptyCellsSoTheyNeverEraseATextOrCreateOne()
        {
            var plan = TranslationCsv.Plan(Sample(), "Key,en,es\nplay,,\nquit,,\n", false);

            Assert.IsFalse(plan.HasChanges);
        }

        [Test]
        public void Plan_SkipsUnknownKeysUnlessAskedToAddThem()
        {
            var csv = "Key,es\nnew_key,Nuevo\n";

            var skipped = TranslationCsv.Plan(Sample(), csv, false);
            var added = TranslationCsv.Plan(Sample(), csv, true);

            Assert.IsFalse(skipped.HasChanges);
            Assert.AreEqual(1, skipped.Problems.Count);
            Assert.AreEqual(1, added.Changes.Count);
            Assert.IsTrue(added.Changes[0].IsNewKey);
            Assert.AreEqual(1, added.NewKeys);
        }

        [Test]
        public void Plan_ReportsUnknownLanguageColumnsAndIgnoresThem()
        {
            var plan = TranslationCsv.Plan(Sample(), "Key,fr,es\nplay,Jouer,Jugar ya\n", false);

            CollectionAssert.AreEqual(new[] { "fr" }, plan.UnknownLanguages);
            Assert.AreEqual(1, plan.Changes.Count);
            Assert.AreEqual("es", plan.Changes[0].Language);
        }

        [Test]
        public void Plan_MatchesLanguageCodesIgnoringCase()
        {
            var plan = TranslationCsv.Plan(Sample(), "Key,ES\nplay,Jugar ya\n", false);

            Assert.AreEqual("es", plan.Changes.Single().Language);
        }

        [Test]
        public void Plan_UsesOnlyTheFirstRowOfARepeatedKey()
        {
            var plan = TranslationCsv.Plan(Sample(), "Key,es\nplay,Uno\nplay,Dos\n", false);

            Assert.AreEqual("Uno", plan.Changes.Single().NewText);
            Assert.AreEqual(1, plan.Problems.Count);
        }

        [Test]
        public void Plan_RejectsAFileWithoutAKeyColumnOrWithNoContent()
        {
            Assert.IsTrue(TranslationCsv.Plan(Sample(), "Name,es\nplay,Jugar\n", false).HasError);
            Assert.IsTrue(TranslationCsv.Plan(Sample(), string.Empty, false).HasError);
        }

        [Test]
        public void ApplyTo_WritesTheChangesIntoTheSet()
        {
            var set = Sample();

            TranslationCsv.Plan(set, "Key,en,es\nplay,Play now,\nextra,Extra,Extra es\n", true).ApplyTo(set);

            Assert.AreEqual("Play now", set.Get("en", "play"));
            Assert.AreEqual("Jugar", set.Get("es", "play"));
            Assert.AreEqual("Extra es", set.Get("es", "extra"));
            Assert.IsTrue(set.ContainsKey("extra"));
        }
    }
}
