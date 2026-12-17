using System.IO;
using NUnit.Framework;
using Studio.Editor.Core;
using UnityEngine;

namespace Studio.Editor.Tests
{
    public sealed class StudioToolStateTests
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "studio-tool-state-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [Test]
        public void Touch_MovesTheItemToTheFront_WithoutDuplicates()
        {
            var state = new StudioToolState("tool");
            state.Touch("a");
            state.Touch("b");
            state.Touch("a");

            CollectionAssert.AreEqual(new[] { "a", "b" }, state.Recents);
        }

        [Test]
        public void Touch_KeepsOnlyTheNewestItems()
        {
            var state = new StudioToolState("tool");
            for (var i = 0; i < StudioToolState.MaxRecents + 5; i++)
            {
                state.Touch("item" + i);
            }

            Assert.AreEqual(StudioToolState.MaxRecents, state.Recents.Count);
            Assert.AreEqual("item" + (StudioToolState.MaxRecents + 4), state.Recents[0]);
        }

        [Test]
        public void Touch_IgnoresEmptyNames()
        {
            var state = new StudioToolState("tool");
            state.Touch(null);
            state.Touch("   ");

            Assert.IsEmpty(state.Recents);
        }

        [Test]
        public void ToggleFavorite_AddsAndRemoves()
        {
            var state = new StudioToolState("tool");

            Assert.IsTrue(state.ToggleFavorite("a"));
            Assert.IsTrue(state.IsFavorite("a"));
            Assert.IsFalse(state.ToggleFavorite("a"));
            Assert.IsFalse(state.IsFavorite("a"));
        }

        [Test]
        public void SavePreset_ReplacesTheSameNameIgnoringCase()
        {
            var state = new StudioToolState("tool");
            Assert.IsTrue(state.SavePreset("Hills", "{\"a\":1}", out var firstReplaced));
            Assert.IsTrue(state.SavePreset("hills", "{\"a\":2}", out var secondReplaced));

            Assert.IsFalse(firstReplaced);
            Assert.IsTrue(secondReplaced);
            Assert.AreEqual(1, state.Presets.Count);
            Assert.IsTrue(state.TryGetPreset("HILLS", out var json));
            Assert.AreEqual("{\"a\":2}", json);
        }

        [Test]
        public void SavePreset_RefusesEmptyNamesAndEmptyValues()
        {
            var state = new StudioToolState("tool");

            Assert.IsFalse(state.SavePreset("  ", "{}", out _));
            Assert.IsFalse(state.SavePreset("name", string.Empty, out _));
            Assert.IsEmpty(state.Presets);
        }

        [Test]
        public void SavePreset_RefusesANewOneWhenFull_ButStillReplaces()
        {
            var state = new StudioToolState("tool");
            for (var i = 0; i < StudioToolState.MaxPresets; i++)
            {
                Assert.IsTrue(state.SavePreset("p" + i, "{}", out _));
            }

            Assert.IsFalse(state.SavePreset("one more", "{}", out _));
            Assert.IsTrue(state.SavePreset("p0", "{\"x\":1}", out var replaced));
            Assert.IsTrue(replaced);
        }

        [Test]
        public void NormalizePresetName_TrimsAndCutsLongNames()
        {
            Assert.AreEqual("abc", StudioToolState.NormalizePresetName("  abc  "));
            Assert.AreEqual(string.Empty, StudioToolState.NormalizePresetName(null));
            Assert.AreEqual(StudioToolState.MaxPresetNameLength, StudioToolState.NormalizePresetName(new string('x', 200)).Length);
        }

        [Test]
        public void PresetNames_AreSortedIgnoringCase()
        {
            var state = new StudioToolState("tool");
            state.SavePreset("beta", "{}", out _);
            state.SavePreset("Alpha", "{}", out _);

            CollectionAssert.AreEqual(new[] { "Alpha", "beta" }, state.PresetNames());
        }

        [Test]
        public void DeletePreset_RemovesIt()
        {
            var state = new StudioToolState("tool");
            state.SavePreset("a", "{}", out _);

            Assert.IsTrue(state.DeletePreset("A"));
            Assert.IsFalse(state.DeletePreset("a"));
            Assert.IsFalse(state.TryGetPreset("a", out _));
        }

        [Test]
        public void Store_KeepsEveryToolSeparate_AndSurvivesAReload()
        {
            var path = Path.Combine(_directory, "state.json");
            var store = new StudioToolStateStore(path);
            store.For("one").Touch("a");
            store.For("one").ToggleFavorite("b");
            store.For("two").SavePreset("preset", "{\"v\":1}", out _);
            Assert.IsTrue(store.Save());

            var again = new StudioToolStateStore(path);
            CollectionAssert.AreEqual(new[] { "a" }, again.For("one").Recents);
            Assert.IsTrue(again.For("one").IsFavorite("b"));
            Assert.IsTrue(again.For("two").TryGetPreset("preset", out var json));
            Assert.AreEqual("{\"v\":1}", json);
            Assert.IsEmpty(again.For("three").Recents);
        }

        [Test]
        public void Store_WithNoFile_StartsEmpty()
        {
            var store = new StudioToolStateStore(Path.Combine(_directory, "missing.json"));

            Assert.IsEmpty(store.For("tool").Recents);
            Assert.IsFalse(File.Exists(store.FilePath));
        }

        [Test]
        public void Store_WithAnUnreadableFile_KeepsACopyAndStartsEmpty()
        {
            var path = Path.Combine(_directory, "state.json");
            File.WriteAllText(path, "{ this is not json");
            var store = new StudioToolStateStore(path);

            Assert.IsEmpty(store.For("tool").Recents);
            Assert.IsTrue(File.Exists(path + ".bad"));
        }

        [Test]
        public void Store_Reload_ReadsTheFileAgain()
        {
            var path = Path.Combine(_directory, "state.json");
            var store = new StudioToolStateStore(path);
            store.For("tool").Touch("saved");
            store.Save();
            store.For("tool").Touch("not saved");

            store.Reload();

            CollectionAssert.AreEqual(new[] { "saved" }, store.For("tool").Recents);
        }
    }
}
