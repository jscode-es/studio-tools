using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.ProjectSetup.Tests
{
    public sealed class ProjectStructurePlannerTests
    {
        private static ProjectStructureDefinition Definition(params string[] paths)
        {
            return ProjectStructureDefinition.Create(paths, out _);
        }

        private static FolderState Lookup(Dictionary<string, FolderState> states, string path)
        {
            return states.TryGetValue(path, out var state) ? state : FolderState.Missing;
        }

        [Test]
        public void Analyze_AllPresent_IsComplete()
        {
            var report = ProjectStructurePlanner.Analyze(Definition("A/B"), _ => FolderState.Present);

            Assert.IsTrue(report.IsComplete);
            Assert.AreEqual(2, report.PresentCount);
            Assert.AreEqual(0, report.MissingCount);
        }

        [Test]
        public void Analyze_CountsMissingFolders()
        {
            var states = new Dictionary<string, FolderState> { { "A", FolderState.Present } };

            var report = ProjectStructurePlanner.Analyze(Definition("A/B", "C"), path => Lookup(states, path));

            Assert.IsFalse(report.IsComplete);
            Assert.AreEqual(1, report.PresentCount);
            Assert.AreEqual(2, report.MissingCount);
        }

        [Test]
        public void Analyze_ConflictBlocksChildren()
        {
            var states = new Dictionary<string, FolderState> { { "A", FolderState.Conflict } };

            var report = ProjectStructurePlanner.Analyze(Definition("A/B/C"), path => Lookup(states, path));

            CollectionAssert.AreEqual(
                new[] { FolderState.Conflict, FolderState.Blocked, FolderState.Blocked },
                report.Items.Select(item => item.State));
            Assert.AreEqual(3, report.ProblemCount);
            Assert.IsFalse(report.IsComplete);
        }

        [Test]
        public void Analyze_ReportsNameDepthAndParent()
        {
            var report = ProjectStructurePlanner.Analyze(Definition("A/B"), _ => FolderState.Present);

            var child = report.Items[1];
            Assert.AreEqual("B", child.Name);
            Assert.AreEqual("A", child.ParentPath);
            Assert.AreEqual(1, child.Depth);
            Assert.IsNull(report.Items[0].ParentPath);
        }
    }
}
