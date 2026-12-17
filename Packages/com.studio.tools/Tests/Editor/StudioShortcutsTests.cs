using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Tests
{
    public sealed class StudioShortcutsTests
    {
        private sealed class FixedSource : IStudioShortcutSource
        {
            private readonly StudioShortcut[] _shortcuts;

            public FixedSource(params StudioShortcut[] shortcuts)
            {
                _shortcuts = shortcuts;
            }

            public IEnumerable<StudioShortcut> GetShortcuts() => _shortcuts;
        }

        private sealed class ThrowingSource : IStudioShortcutSource
        {
            public IEnumerable<StudioShortcut> GetShortcuts() => throw new InvalidOperationException("boom");
        }

        private sealed class NullSource : IStudioShortcutSource
        {
            public IEnumerable<StudioShortcut> GetShortcuts() => null;
        }

        [Test]
        public void Collect_SortsByToolThenDescription()
        {
            var result = StudioShortcuts.Collect(new IStudioShortcutSource[]
            {
                new FixedSource(
                    new StudioShortcut("Zeta", "Z", "last"),
                    new StudioShortcut("Alpha", "B", "second"),
                    new StudioShortcut("Alpha", "A", "first")),
            });

            CollectionAssert.AreEqual(new[] { "first", "second", "last" }, result.Select(s => s.Description).ToArray());
        }

        [Test]
        public void Collect_DropsInvalidShortcuts_AndReportsThem()
        {
            var reports = new List<string>();
            var result = StudioShortcuts.Collect(new IStudioShortcutSource[]
            {
                new FixedSource(
                    new StudioShortcut("Tool", "", "no keys"),
                    new StudioShortcut("", "K", "no tool"),
                    new StudioShortcut("Tool", "K", " "),
                    new StudioShortcut("Tool", "K", "valid")),
            }, reports.Add);

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(3, reports.Count);
        }

        [Test]
        public void Collect_DropsExactDuplicates()
        {
            var shortcut = new StudioShortcut("Tool", "K", "do it");
            var result = StudioShortcuts.Collect(new IStudioShortcutSource[]
            {
                new FixedSource(shortcut),
                new FixedSource(new StudioShortcut("tool", "k", "DO IT")),
            });

            Assert.AreEqual(1, result.Count);
        }

        [Test]
        public void Collect_SurvivesASourceThatThrowsOrReturnsNull()
        {
            var reports = new List<string>();
            var result = StudioShortcuts.Collect(new IStudioShortcutSource[]
            {
                new ThrowingSource(),
                new NullSource(),
                null,
                new FixedSource(new StudioShortcut("Tool", "K", "still here")),
            }, reports.Add);

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(1, reports.Count);
            StringAssert.Contains("boom", reports[0]);
        }

        [Test]
        public void Collect_WithNoSources_IsEmpty()
        {
            Assert.IsEmpty(StudioShortcuts.Collect(null));
        }

        [Test]
        public void DefaultShortcut_IsNotValid()
        {
            Assert.IsFalse(default(StudioShortcut).IsValid);
            Assert.AreEqual(string.Empty, default(StudioShortcut).Tool);
        }

        [Test]
        public void Filter_SearchesToolKeysAndDescription()
        {
            var all = new List<StudioShortcut>
            {
                new StudioShortcut("Prefab Painter", "Shift + drag", "Erase prefabs"),
                new StudioShortcut("Terrain", "Ctrl + Z", "Undo the last brush"),
            };

            Assert.AreEqual(1, StudioShortcuts.Filter(all, "painter").Count);
            Assert.AreEqual(1, StudioShortcuts.Filter(all, "shift").Count);
            Assert.AreEqual(1, StudioShortcuts.Filter(all, "undo brush").Count);
            Assert.AreEqual(2, StudioShortcuts.Filter(all, "").Count);
            Assert.AreEqual(0, StudioShortcuts.Filter(null, "x").Count);
        }
    }
}
