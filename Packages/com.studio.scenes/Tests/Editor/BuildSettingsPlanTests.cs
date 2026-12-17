using System.Collections.Generic;
using NUnit.Framework;

namespace Studio.Editor.Modules.SceneLoading.Tests
{
    public sealed class BuildSettingsPlanTests
    {
        private static List<BuildEntry> Entries(params BuildEntry[] entries)
        {
            return new List<BuildEntry>(entries);
        }

        private static BuildEntry On(string path) => new BuildEntry(path, true);

        private static BuildEntry Off(string path) => new BuildEntry(path, false);

        [Test]
        public void ARequiredSceneThatIsMissing_IsAppended()
        {
            var plan = BuildSettingsPlan.Build(Entries(On("A")), new[] { "A", "B" }, string.Empty, null);

            CollectionAssert.AreEqual(new[] { "B" }, plan.Added);
            Assert.AreEqual(2, plan.Result.Count);
            Assert.AreEqual("B", plan.Result[1].Path);
            Assert.IsTrue(plan.Result[1].Enabled);
            Assert.IsTrue(plan.HasChanges);
        }

        [Test]
        public void ADisabledRequiredScene_IsEnabledInPlace()
        {
            var plan = BuildSettingsPlan.Build(Entries(On("A"), Off("B")), new[] { "B" }, string.Empty, null);

            CollectionAssert.AreEqual(new[] { "B" }, plan.Enabled);
            Assert.IsTrue(plan.Result[1].Enabled);
            Assert.AreEqual(0, plan.Added.Count);
        }

        [Test]
        public void TheBootstrapScene_IsAddedAndMovedFirst()
        {
            var plan = BuildSettingsPlan.Build(Entries(On("A")), new[] { "A" }, "Boot", null);

            CollectionAssert.AreEqual(new[] { "Boot" }, plan.Added);
            Assert.IsTrue(plan.BootstrapMoved);
            Assert.AreEqual("Boot", plan.Result[0].Path);
            Assert.AreEqual("A", plan.Result[1].Path);
        }

        [Test]
        public void ABootstrapSceneThatIsDisabledAndLast_IsEnabledAndMovedFirst()
        {
            var plan = BuildSettingsPlan.Build(Entries(On("A"), On("B"), Off("Boot")), null, "Boot", null);

            CollectionAssert.AreEqual(new[] { "Boot" }, plan.Enabled);
            Assert.IsTrue(plan.BootstrapMoved);
            Assert.AreEqual("Boot", plan.Result[0].Path);
            Assert.IsTrue(plan.Result[0].Enabled);
            Assert.AreEqual("A", plan.Result[1].Path);
            Assert.AreEqual("B", plan.Result[2].Path);
        }

        [Test]
        public void WhenEverythingIsInPlace_ThereAreNoChanges()
        {
            var plan = BuildSettingsPlan.Build(Entries(On("Boot"), On("A")), new[] { "A" }, "Boot", null);

            Assert.IsFalse(plan.HasChanges);
            Assert.IsFalse(plan.BootstrapMoved);
        }

        [Test]
        public void ScenesNoGroupUses_AreKept()
        {
            var plan = BuildSettingsPlan.Build(Entries(On("X")), new[] { "A" }, string.Empty, null);

            Assert.AreEqual(2, plan.Result.Count);
            Assert.AreEqual("X", plan.Result[0].Path);
            Assert.AreEqual("A", plan.Result[1].Path);
        }

        [Test]
        public void EntriesWhoseFileIsGone_AreReportedAndKept()
        {
            var plan = BuildSettingsPlan.Build(Entries(On("A"), On("Gone")), null, string.Empty, new[] { "A" });

            CollectionAssert.AreEqual(new[] { "Gone" }, plan.MissingFiles);
            Assert.AreEqual(2, plan.Result.Count);
            Assert.IsFalse(plan.HasChanges);
        }

        [Test]
        public void WithoutAListOfExistingScenes_NothingIsReportedMissing()
        {
            var plan = BuildSettingsPlan.Build(Entries(On("Gone")), null, string.Empty, null);

            Assert.AreEqual(0, plan.MissingFiles.Count);
        }

        [Test]
        public void RepeatedRequiredScenes_AreAddedOnce()
        {
            var plan = BuildSettingsPlan.Build(Entries(), new[] { "A", "A", string.Empty }, string.Empty, null);

            Assert.AreEqual(1, plan.Added.Count);
            Assert.AreEqual(1, plan.Result.Count);
        }
    }
}
