using System.Collections.Generic;
using NUnit.Framework;

namespace Studio.Editor.Modules.ProjectSetup.Tests
{
    public sealed class ProjectStructureApplierTests
    {
        private static ProjectStructureReport Report(Dictionary<string, FolderState> states, params string[] paths)
        {
            var definition = ProjectStructureDefinition.Create(paths, out _);
            return ProjectStructurePlanner.Analyze(
                definition,
                path => states.TryGetValue(path, out var state) ? state : FolderState.Missing);
        }

        [Test]
        public void CreateMissing_CreatesOnlyMissingFoldersParentsFirst()
        {
            var report = Report(new Dictionary<string, FolderState> { { "A", FolderState.Present } }, "A/B/C", "D");
            var calls = new List<string>();

            var result = ProjectStructureApplier.CreateMissing(report, (parent, name) =>
            {
                calls.Add(parent + "|" + name);
                return true;
            });

            CollectionAssert.AreEqual(new[] { "Assets/A|B", "Assets/A/B|C", "Assets|D" }, calls);
            CollectionAssert.AreEqual(new[] { "A/B", "A/B/C", "D" }, result.Created);
            Assert.IsEmpty(result.Errors);
        }

        [Test]
        public void CreateMissing_AllPresent_CreatesNothing()
        {
            var report = Report(new Dictionary<string, FolderState> { { "A", FolderState.Present } }, "A");
            var called = false;

            var result = ProjectStructureApplier.CreateMissing(report, (_, __) =>
            {
                called = true;
                return true;
            });

            Assert.IsFalse(called);
            Assert.IsEmpty(result.Created);
        }

        [Test]
        public void CreateMissing_ConflictsAreNeverTouched()
        {
            var report = Report(new Dictionary<string, FolderState> { { "A", FolderState.Conflict } }, "A/B", "C");
            var calls = new List<string>();

            var result = ProjectStructureApplier.CreateMissing(report, (parent, name) =>
            {
                calls.Add(parent + "|" + name);
                return true;
            });

            CollectionAssert.AreEqual(new[] { "Assets|C" }, calls);
            CollectionAssert.AreEqual(new[] { "C" }, result.Created);
        }

        [Test]
        public void CreateMissing_FailedParent_SkipsChildrenAndReportsErrors()
        {
            var report = Report(new Dictionary<string, FolderState>(), "A/B", "C");

            var result = ProjectStructureApplier.CreateMissing(report, (_, name) => name != "A");

            CollectionAssert.AreEqual(new[] { "C" }, result.Created);
            Assert.AreEqual(2, result.Errors.Count);
        }
    }
}
