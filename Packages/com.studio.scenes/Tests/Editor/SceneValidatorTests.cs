using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.SceneLoading.Tests
{
    public sealed class SceneValidatorTests
    {
        /// <summary>A project where everything is right: a Bootstrap scene first in the build and one group of two scenes.</summary>
        private static SceneSnapshot Clean()
        {
            var snapshot = new SceneSnapshot { Bootstrap = "Boot", StartGroupId = "g1" };
            snapshot.ExistingScenes.AddRange(new[] { "Boot", "A", "B" });
            snapshot.Build.Add(new BuildEntry("Boot", true));
            snapshot.Build.Add(new BuildEntry("A", true));
            snapshot.Build.Add(new BuildEntry("B", true));
            var group = new GroupInfo { Name = "G1", Id = "g1", Main = "A" };
            group.Additive.Add("B");
            snapshot.Groups.Add(group);
            return snapshot;
        }

        private static SceneReport Run(SceneSnapshot snapshot, SceneRules rules = null)
        {
            return SceneValidator.Analyze(snapshot, rules ?? SceneRules.Default());
        }

        private static int Count(SceneReport report, SceneRule rule)
        {
            return report.Findings.Count(f => f.Rule == rule);
        }

        [Test]
        public void ACleanProject_HasNoFindings()
        {
            var report = Run(Clean());

            Assert.AreEqual(0, report.Findings.Count);
            Assert.AreEqual("3 scene(s), 1 group(s): 0 error(s), 0 warning(s).", report.Summary());
        }

        [Test]
        public void AGroupWithoutAMainScene_IsAnError()
        {
            var snapshot = Clean();
            snapshot.Groups[0].Main = string.Empty;

            var report = Run(snapshot);

            Assert.AreEqual(1, Count(report, SceneRule.GroupWithoutMain));
            Assert.AreEqual(1, report.Count(SceneSeverity.Error));
        }

        [Test]
        public void ASceneThatNoLongerExists_IsAnError()
        {
            var snapshot = Clean();
            snapshot.Groups[0].Additive.Add("Moved");

            var report = Run(snapshot);

            Assert.AreEqual(1, Count(report, SceneRule.SceneFileMissing));
            StringAssert.Contains("Moved", report.Findings.First(f => f.Rule == SceneRule.SceneFileMissing).Message);
        }

        [Test]
        public void ASceneMissingFromTheBuild_IsAnError_AndSoIsADisabledOne()
        {
            var missing = Clean();
            missing.Build.RemoveAt(2);
            var disabled = Clean();
            disabled.Build[2] = new BuildEntry("B", false);

            Assert.AreEqual(1, Count(Run(missing), SceneRule.SceneNotInBuild));
            Assert.AreEqual(1, Count(Run(disabled), SceneRule.SceneNotInBuild));
        }

        [Test]
        public void TheSameIdTwice_IsAnError_IgnoringCase()
        {
            var snapshot = Clean();
            snapshot.Groups.Add(new GroupInfo { Name = "Other", Id = "G1", Main = "A" });

            var report = Run(snapshot);

            Assert.AreEqual(1, Count(report, SceneRule.DuplicateGroupId));
            Assert.AreEqual(SceneSeverity.Error, report.Findings.First(f => f.Rule == SceneRule.DuplicateGroupId).Severity);
        }

        [Test]
        public void AnIdWithSpaces_IsAWarning()
        {
            var snapshot = Clean();
            snapshot.Groups[0].Id = "level one";

            var report = Run(snapshot);

            Assert.AreEqual(1, Count(report, SceneRule.GroupBadId));
            Assert.AreEqual(1, report.Count(SceneSeverity.Warning));
        }

        [Test]
        public void ARepeatedSceneInAGroup_IsAWarning()
        {
            var repeated = Clean();
            repeated.Groups[0].Additive.Add("B");
            var sameAsMain = Clean();
            sameAsMain.Groups[0].Additive.Add("A");

            Assert.AreEqual(1, Count(Run(repeated), SceneRule.DuplicateSceneInGroup));
            Assert.AreEqual(1, Count(Run(sameAsMain), SceneRule.DuplicateSceneInGroup));
        }

        [Test]
        public void ABuildEntryWhoseFileIsGone_IsAWarning()
        {
            var snapshot = Clean();
            snapshot.Build.Add(new BuildEntry("Gone", true));

            var report = Run(snapshot);

            Assert.AreEqual(1, Count(report, SceneRule.BuildEntryFileMissing));
            Assert.AreEqual(0, report.Count(SceneSeverity.Error));
        }

        [Test]
        public void ABootstrapSceneThatIsNotFirst_IsAWarning()
        {
            var snapshot = Clean();
            snapshot.Build.Clear();
            snapshot.Build.Add(new BuildEntry("A", true));
            snapshot.Build.Add(new BuildEntry("Boot", true));
            snapshot.Build.Add(new BuildEntry("B", true));

            var report = Run(snapshot);

            Assert.AreEqual(1, Count(report, SceneRule.BootstrapNotFirst));
            Assert.AreEqual(0, report.Count(SceneSeverity.Error));
        }

        [Test]
        public void ABootstrapSceneOutOfTheBuild_IsAnErrorAndNotAlsoAnOrderWarning()
        {
            var snapshot = Clean();
            snapshot.Build.RemoveAt(0);

            var report = Run(snapshot);

            Assert.AreEqual(1, Count(report, SceneRule.SceneNotInBuild));
            Assert.AreEqual(0, Count(report, SceneRule.BootstrapNotFirst));
        }

        [Test]
        public void ABootstrapSceneThatDoesNotExist_IsAnError()
        {
            var snapshot = Clean();
            snapshot.Bootstrap = "Lost";

            Assert.AreEqual(1, Count(Run(snapshot), SceneRule.SceneFileMissing));
        }

        [Test]
        public void APersistentSceneThatDoesNotExist_IsAnError()
        {
            var snapshot = Clean();
            snapshot.Persistent.Add("Audio");

            Assert.AreEqual(1, Count(Run(snapshot), SceneRule.SceneFileMissing));
        }

        [Test]
        public void NoStartGroup_IsOnlyInformation()
        {
            var snapshot = Clean();
            snapshot.StartGroupId = string.Empty;

            var report = Run(snapshot);

            Assert.AreEqual(1, Count(report, SceneRule.NoStartGroup));
            Assert.AreEqual(SceneSeverity.Info, report.Findings[0].Severity);
        }

        [Test]
        public void ScenesNoGroupUses_AreOnlyMentionedWhenAsked()
        {
            var snapshot = Clean();
            snapshot.ExistingScenes.Add("Test");
            snapshot.Build.Add(new BuildEntry("Test", true));

            Assert.AreEqual(0, Count(Run(snapshot), SceneRule.SceneInNoGroup));
            var report = Run(snapshot, new SceneRules(true));
            Assert.AreEqual(1, Count(report, SceneRule.SceneInNoGroup));
            Assert.AreEqual("Test", report.Findings.First(f => f.Rule == SceneRule.SceneInNoGroup).Location);
        }

        [Test]
        public void TheBootstrapAndPersistentScenes_CountAsUsed()
        {
            var snapshot = Clean();
            snapshot.ExistingScenes.Add("Audio");
            snapshot.Build.Add(new BuildEntry("Audio", true));
            snapshot.Persistent.Add("Audio");

            Assert.AreEqual(0, Count(Run(snapshot, new SceneRules(true)), SceneRule.SceneInNoGroup));
        }

        [Test]
        public void Findings_AreSortedBySeverityFirst()
        {
            var snapshot = Clean();
            snapshot.Groups[0].Id = "bad id";
            snapshot.Groups[0].Main = string.Empty;

            var report = Run(snapshot);

            Assert.AreEqual(SceneSeverity.Error, report.Findings[0].Severity);
            Assert.AreEqual(SceneSeverity.Warning, report.Findings[report.Findings.Count - 1].Severity);
        }

        [TestCase("level1", true)]
        [TestCase("Main-Menu_2", true)]
        [TestCase("", false)]
        [TestCase("two words", false)]
        [TestCase("accénto", false)]
        [TestCase("a/b", false)]
        public void IsValidId_AcceptsOnlyLettersNumbersDashAndUnderscore(string id, bool expected)
        {
            Assert.AreEqual(expected, SceneValidator.IsValidId(id));
        }
    }
}
