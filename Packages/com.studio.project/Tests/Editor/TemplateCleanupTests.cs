using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.ProjectSetup.Tests
{
    public sealed class TemplateCleanupTests
    {
        private sealed class FakeCatalog : IAssetCatalog
        {
            private readonly HashSet<string> _paths;

            public FakeCatalog(params string[] paths)
            {
                _paths = new HashSet<string>(paths);
            }

            public bool Exists(string assetPath) => _paths.Contains(assetPath);

            public IReadOnlyList<string> GetChildren(string folderPath)
            {
                return _paths
                    .Where(path => path.StartsWith(folderPath + "/") && path.IndexOf('/', folderPath.Length + 1) < 0)
                    .OrderBy(path => path, StringComparer.Ordinal)
                    .ToList();
            }
        }

        private sealed class FakeOperations : IAssetOperations
        {
            public readonly List<string> Log = new List<string>();
            public readonly HashSet<string> FailingMoves = new HashSet<string>();
            public bool FolderIsEmpty = true;
            public bool EnsureSucceeds = true;
            public bool TrashSucceeds = true;

            public bool EnsureFolder(string assetPath)
            {
                Log.Add("ensure " + assetPath);
                return EnsureSucceeds;
            }

            public string Move(string source, string target)
            {
                Log.Add("move " + source + " > " + target);
                return FailingMoves.Contains(source) ? "locked" : string.Empty;
            }

            public bool MoveToTrash(string assetPath)
            {
                Log.Add("trash " + assetPath);
                return TrashSucceeds;
            }

            public bool IsFolderEmpty(string folderPath) => FolderIsEmpty;
        }

        private static FakeCatalog UrpTemplate()
        {
            return new FakeCatalog(
                "Assets/Readme.asset",
                "Assets/InputSystem_Actions.inputactions",
                "Assets/Scenes",
                "Assets/Scenes/SampleScene.unity",
                "Assets/Settings",
                "Assets/Settings/PC_RPAsset.asset",
                "Assets/Settings/PC_Renderer.asset",
                "Assets/TutorialInfo",
                "Assets/TutorialInfo/Readme.cs",
                "Assets/TutorialInfo/Icons");
        }

        [Test]
        public void Plan_CleanProject_HasNoChanges()
        {
            var plan = TemplateCleanupPlanner.Plan(new FakeCatalog("Assets/_Project", "Assets/_Project/Scenes"));

            Assert.IsFalse(plan.HasChanges);
            Assert.IsEmpty(plan.Skipped);
        }

        [Test]
        public void Plan_UrpTemplate_ListsTutorialTrashAndMoves()
        {
            var plan = TemplateCleanupPlanner.Plan(UrpTemplate());

            var moves = plan.Actions.Where(a => a.Kind == CleanupActionKind.Move).Select(a => a.Source + ">" + a.Target);
            CollectionAssert.AreEqual(
                new[]
                {
                    "Assets/Scenes/SampleScene.unity>Assets/_Project/Scenes/SampleScene.unity",
                    "Assets/Settings/PC_RPAsset.asset>Assets/_Project/Settings/PC_RPAsset.asset",
                    "Assets/Settings/PC_Renderer.asset>Assets/_Project/Settings/PC_Renderer.asset",
                    "Assets/InputSystem_Actions.inputactions>Assets/_Project/Settings/InputSystem_Actions.inputactions",
                },
                moves);

            var trashed = plan.Actions.Where(a => a.Kind == CleanupActionKind.MoveToTrash).Select(a => a.Source);
            CollectionAssert.AreEquivalent(
                new[] { "Assets/Scenes", "Assets/Settings", "Assets/TutorialInfo", "Assets/Readme.asset" },
                trashed);
        }

        [Test]
        public void Plan_NeverTouchesUnknownRootAssets()
        {
            var catalog = new FakeCatalog("Assets/MyAsset.asset", "Assets/MyFolder", "Assets/MyFolder/File.txt");

            var plan = TemplateCleanupPlanner.Plan(catalog);

            Assert.IsFalse(plan.HasChanges);
            Assert.IsEmpty(plan.Skipped);
        }

        [Test]
        public void Plan_InputActionsAlreadyInTarget_AreSkipped()
        {
            var catalog = new FakeCatalog(
                "Assets/InputSystem_Actions.inputactions",
                "Assets/_Project/Settings/InputSystem_Actions.inputactions");

            var plan = TemplateCleanupPlanner.Plan(catalog);

            Assert.IsFalse(plan.HasChanges);
            Assert.AreEqual(1, plan.Skipped.Count);
        }

        [Test]
        public void Plan_ExistingTarget_IsSkippedAndSourceFolderKept()
        {
            var catalog = new FakeCatalog(
                "Assets/Settings",
                "Assets/Settings/A.asset",
                "Assets/Settings/B.asset",
                "Assets/_Project/Settings/B.asset");

            var plan = TemplateCleanupPlanner.Plan(catalog);

            CollectionAssert.AreEqual(new[] { "Assets/Settings/A.asset" }, plan.Actions.Select(a => a.Source));
            Assert.AreEqual(1, plan.Skipped.Count);
            StringAssert.Contains("Assets/Settings/B.asset", plan.Skipped[0]);
        }

        [Test]
        public void Plan_TutorialWithoutTemplateScript_IsSkipped()
        {
            var plan = TemplateCleanupPlanner.Plan(new FakeCatalog("Assets/TutorialInfo", "Assets/Readme.asset"));

            Assert.IsFalse(plan.HasChanges);
            Assert.AreEqual(2, plan.Skipped.Count);
        }

        [Test]
        public void Describe_ContainsEveryChange()
        {
            var text = TemplateCleanupPlanner.Plan(UrpTemplate()).Describe();

            StringAssert.Contains("Assets/Scenes/SampleScene.unity", text);
            StringAssert.Contains("Assets/TutorialInfo", text);
            StringAssert.Contains("Assets/Readme.asset", text);
        }

        [Test]
        public void Apply_EnsuresTargetFolderBeforeEachMove()
        {
            var operations = new FakeOperations();
            var plan = TemplateCleanupPlanner.Plan(new FakeCatalog("Assets/Scenes", "Assets/Scenes/SampleScene.unity"));

            var result = TemplateCleanupApplier.Apply(plan, operations);

            CollectionAssert.AreEqual(
                new[]
                {
                    "ensure Assets/_Project/Scenes",
                    "move Assets/Scenes/SampleScene.unity > Assets/_Project/Scenes/SampleScene.unity",
                    "trash Assets/Scenes",
                },
                operations.Log);
            Assert.AreEqual(1, result.Moved);
            Assert.AreEqual(1, result.Trashed);
            Assert.IsEmpty(result.Errors);
        }

        [Test]
        public void Apply_FailedMove_ReportsErrorAndKeepsNonEmptyFolder()
        {
            var operations = new FakeOperations { FolderIsEmpty = false };
            operations.FailingMoves.Add("Assets/Scenes/SampleScene.unity");
            var plan = TemplateCleanupPlanner.Plan(new FakeCatalog("Assets/Scenes", "Assets/Scenes/SampleScene.unity"));

            var result = TemplateCleanupApplier.Apply(plan, operations);

            Assert.AreEqual(0, result.Moved);
            Assert.AreEqual(0, result.Trashed);
            Assert.AreEqual(1, result.Errors.Count);
            Assert.IsFalse(operations.Log.Contains("trash Assets/Scenes"));
        }

        [Test]
        public void Apply_TargetFolderCannotBeCreated_SkipsMove()
        {
            var operations = new FakeOperations { EnsureSucceeds = false };
            var plan = TemplateCleanupPlanner.Plan(new FakeCatalog("Assets/Scenes", "Assets/Scenes/SampleScene.unity"));

            var result = TemplateCleanupApplier.Apply(plan, operations);

            Assert.AreEqual(0, result.Moved);
            Assert.IsFalse(operations.Log.Any(line => line.StartsWith("move")));
            Assert.AreEqual(1, result.Errors.Count);
        }

        [Test]
        public void Apply_TrashFailure_IsReported()
        {
            var operations = new FakeOperations { TrashSucceeds = false };
            var plan = TemplateCleanupPlanner.Plan(new FakeCatalog("Assets/TutorialInfo", "Assets/TutorialInfo/Readme.cs"));

            var result = TemplateCleanupApplier.Apply(plan, operations);

            Assert.AreEqual(0, result.Trashed);
            Assert.AreEqual(1, result.Errors.Count);
        }
    }
}
