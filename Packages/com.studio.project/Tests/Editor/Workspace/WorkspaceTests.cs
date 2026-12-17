using System.Collections.Generic;
using NUnit.Framework;

namespace Studio.Editor.Modules.Workspace.Tests
{
    public sealed class WorkspaceTests
    {
        [TestCase("--- Environment ---", true, "Environment")]
        [TestCase("=== UI ===", true, "UI")]
        [TestCase("___ Lighting", true, "Lighting")]
        [TestCase("  ## Managers ##  ", true, "Managers")]
        [TestCase("----", true, "")]
        [TestCase("- - Spaced - -", true, "Spaced")]
        [TestCase("-Single", false, "")]
        [TestCase("Player", false, "")]
        [TestCase("Player --- Boss", false, "")]
        [TestCase("", false, "")]
        [TestCase("   ", false, "")]
        [TestCase(null, false, "")]
        public void Separator_RecognizesHeaders(string name, bool expected, string expectedTitle)
        {
            Assert.AreEqual(expected, WorkspaceSeparator.TryParse(name, out var title));
            Assert.AreEqual(expectedTitle, title);
        }

        [TestCase("Environment", "--- Environment ---")]
        [TestCase("  Audio ", "--- Audio ---")]
        [TestCase("", WorkspaceSeparator.DefaultName)]
        [TestCase(null, WorkspaceSeparator.DefaultName)]
        public void Separator_MakesANameThatItRecognizes(string title, string expectedName)
        {
            var name = WorkspaceSeparator.MakeName(title);

            Assert.AreEqual(expectedName, name);
            Assert.IsTrue(WorkspaceSeparator.TryParse(name, out _));
        }

        [Test]
        public void Rules_MatchByPrefixContainsTagLayerAndComponent()
        {
            var info = new WorkspaceObjectInfo("Enemy_Spawner", "Respawn", "Enemies", new[] { "Transform", "Camera" });

            Assert.IsTrue(WorkspaceRuleMatcher.Matches(Rule(WorkspaceMatchKind.NamePrefix, "enemy"), info));
            Assert.IsFalse(WorkspaceRuleMatcher.Matches(Rule(WorkspaceMatchKind.NamePrefix, "Spawner"), info));
            Assert.IsTrue(WorkspaceRuleMatcher.Matches(Rule(WorkspaceMatchKind.NameContains, "SPAWN"), info));
            Assert.IsTrue(WorkspaceRuleMatcher.Matches(Rule(WorkspaceMatchKind.Tag, "Respawn"), info));
            Assert.IsFalse(WorkspaceRuleMatcher.Matches(Rule(WorkspaceMatchKind.Tag, "respawn"), info));
            Assert.IsTrue(WorkspaceRuleMatcher.Matches(Rule(WorkspaceMatchKind.Layer, "Enemies"), info));
            Assert.IsTrue(WorkspaceRuleMatcher.Matches(Rule(WorkspaceMatchKind.Component, "camera"), info));
            Assert.IsFalse(WorkspaceRuleMatcher.Matches(Rule(WorkspaceMatchKind.Component, "Light"), info));
        }

        [Test]
        public void Rules_EmptyPatternNeverMatches()
        {
            var info = new WorkspaceObjectInfo("Anything", "Untagged", "Default", null);

            Assert.IsFalse(WorkspaceRuleMatcher.Matches(Rule(WorkspaceMatchKind.NameContains, string.Empty), info));
        }

        [Test]
        public void Find_ReturnsTheFirstEnabledMatch()
        {
            var disabled = Rule(WorkspaceMatchKind.NamePrefix, "Boss");
            disabled.enabled = false;
            var first = Rule(WorkspaceMatchKind.NameContains, "oss");
            var second = Rule(WorkspaceMatchKind.NamePrefix, "Boss");
            var info = new WorkspaceObjectInfo("Boss", "Untagged", "Default", null);

            var found = WorkspaceRuleMatcher.Find(new List<WorkspaceRule> { null, disabled, first, second }, info);

            Assert.AreSame(first, found);
            Assert.IsNull(WorkspaceRuleMatcher.Find(new List<WorkspaceRule>(), info));
            Assert.IsNull(WorkspaceRuleMatcher.Find(null, info));
        }

        [Test]
        public void NeedsComponents_OnlyWhenAnEnabledRuleUsesThem()
        {
            var byName = Rule(WorkspaceMatchKind.NamePrefix, "A");
            var byComponent = Rule(WorkspaceMatchKind.Component, "Camera");

            Assert.IsFalse(WorkspaceRuleMatcher.NeedsComponents(new List<WorkspaceRule> { byName }));
            Assert.IsTrue(WorkspaceRuleMatcher.NeedsComponents(new List<WorkspaceRule> { byName, byComponent }));

            byComponent.enabled = false;
            Assert.IsFalse(WorkspaceRuleMatcher.NeedsComponents(new List<WorkspaceRule> { byName, byComponent }));
            Assert.IsFalse(WorkspaceRuleMatcher.NeedsComponents(null));
        }

        [Test]
        public void Defaults_AreUsableRules()
        {
            var rules = WorkspaceDefaults.Rules();

            Assert.IsNotEmpty(rules);
            foreach (var rule in rules)
            {
                Assert.IsTrue(rule.enabled);
                Assert.IsNotEmpty(rule.pattern);
            }

            var info = new WorkspaceObjectInfo("Main Camera", "MainCamera", "Default", new[] { "Transform", "Camera", "AudioListener" });
            Assert.AreEqual("Cameras", WorkspaceRuleMatcher.Find(rules, info).label);
        }

        [Test]
        public void Clone_CopiesEveryField()
        {
            var rule = Rule(WorkspaceMatchKind.Tag, "Player");
            rule.label = "Players";
            rule.icon = "Camera Icon";
            rule.enabled = false;

            var copy = rule.Clone();

            Assert.AreNotSame(rule, copy);
            Assert.AreEqual("Players", copy.label);
            Assert.AreEqual(WorkspaceMatchKind.Tag, copy.kind);
            Assert.AreEqual("Player", copy.pattern);
            Assert.AreEqual("Camera Icon", copy.icon);
            Assert.IsFalse(copy.enabled);
        }

        [Test]
        public void Toggle_AddsAndRemoves()
        {
            var list = new List<string>();

            Assert.IsTrue(WorkspaceLists.Toggle(list, "a"));
            Assert.IsTrue(WorkspaceLists.Toggle(list, "b"));
            Assert.IsFalse(WorkspaceLists.Toggle(list, "a"));
            CollectionAssert.AreEqual(new[] { "b" }, list);
            Assert.IsFalse(WorkspaceLists.Toggle(list, string.Empty));
            Assert.IsFalse(WorkspaceLists.Toggle(list, null));
            Assert.AreEqual(1, list.Count);
        }

        [Test]
        public void PushRecent_PutsTheItemFirstWithoutDuplicates_AndKeepsTheCapacity()
        {
            var list = new List<string> { "a", "b", "c" };

            WorkspaceLists.PushRecent(list, "c", 3);
            CollectionAssert.AreEqual(new[] { "c", "a", "b" }, list);

            WorkspaceLists.PushRecent(list, "d", 3);
            CollectionAssert.AreEqual(new[] { "d", "c", "a" }, list);

            WorkspaceLists.PushRecent(list, string.Empty, 3);
            Assert.AreEqual(3, list.Count);
        }

        [Test]
        public void Move_ShiftsTheItemAndStopsAtTheEnds()
        {
            var list = new List<string> { "a", "b", "c" };

            Assert.IsTrue(WorkspaceLists.Move(list, "c", -1));
            CollectionAssert.AreEqual(new[] { "a", "c", "b" }, list);
            Assert.IsTrue(WorkspaceLists.Move(list, "a", 2));
            CollectionAssert.AreEqual(new[] { "c", "b", "a" }, list);
            Assert.IsFalse(WorkspaceLists.Move(list, "c", -1));
            Assert.IsFalse(WorkspaceLists.Move(list, "a", 1));
            Assert.IsFalse(WorkspaceLists.Move(list, "missing", 1));
            Assert.IsFalse(WorkspaceLists.Move(list, "b", 0));
        }

        [Test]
        public void Lists_RejectNullLists()
        {
            Assert.Throws<System.ArgumentNullException>(() => WorkspaceLists.Toggle(null, "a"));
            Assert.Throws<System.ArgumentNullException>(() => WorkspaceLists.PushRecent(null, "a"));
            Assert.Throws<System.ArgumentNullException>(() => WorkspaceLists.Move(null, "a", 1));
        }

        [Test]
        public void SceneFilter_RequiresEveryWordAndSortsByName()
        {
            var paths = new[]
            {
                "Assets/Scenes/Zoo.unity",
                "Assets/Levels/Forest 01.unity",
                "Assets/Levels/forest 02.unity",
                "Assets/Scenes/Bootstrap.unity",
            };

            CollectionAssert.AreEqual(
                new[] { "Assets/Scenes/Bootstrap.unity", "Assets/Levels/Forest 01.unity", "Assets/Levels/forest 02.unity", "Assets/Scenes/Zoo.unity" },
                WorkspaceSceneFilter.Filter(paths, string.Empty));
            CollectionAssert.AreEqual(
                new[] { "Assets/Levels/Forest 01.unity", "Assets/Levels/forest 02.unity" },
                WorkspaceSceneFilter.Filter(paths, "levels forest"));
            Assert.IsEmpty(WorkspaceSceneFilter.Filter(paths, "forest zoo"));
            Assert.IsEmpty(WorkspaceSceneFilter.Filter(null, "x"));
        }

        [TestCase("Assets/Scenes/Level 1.unity", "Level 1", "Assets/Scenes")]
        [TestCase("Main.unity", "Main", "")]
        [TestCase("Assets/a.b.c.prefab", "a.b.c", "Assets")]
        [TestCase("", "", "")]
        public void SceneFilter_SplitsNameAndFolder(string path, string name, string folder)
        {
            Assert.AreEqual(name, WorkspaceSceneFilter.NameOf(path));
            Assert.AreEqual(folder, WorkspaceSceneFilter.FolderOf(path));
        }

        private static WorkspaceRule Rule(WorkspaceMatchKind kind, string pattern)
        {
            return new WorkspaceRule { kind = kind, pattern = pattern };
        }
    }
}
