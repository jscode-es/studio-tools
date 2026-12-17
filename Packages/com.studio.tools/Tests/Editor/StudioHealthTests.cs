using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Studio.Editor.Core;
using UnityEngine.TestTools;

namespace Studio.Editor.Tests
{
    public sealed class StudioHealthTests
    {
        private class FakeCheck : IStudioPreflightCheck
        {
            private readonly Func<StudioPreflightResult> _run;

            public FakeCheck(string id, string title, Func<StudioPreflightResult> run)
            {
                Id = id;
                Title = title;
                _run = run;
            }

            public string Id { get; }

            public string Title { get; }

            public int Order => 0;

            public int Runs { get; private set; }

            public StudioPreflightResult Run(Action<float> reportProgress)
            {
                Runs++;
                return _run();
            }
        }

        private sealed class FixableCheck : FakeCheck, IStudioPreflightFix
        {
            public FixableCheck(string id, Func<StudioPreflightResult> run)
                : base(id, id, run)
            {
            }

            public string FixLabel => "Fix it";

            public int Fixes { get; private set; }

            public string Fix()
            {
                Fixes++;
                return "Repaired.";
            }
        }

        private static StudioPreflightResult Result(int errors, int warnings, string summary = "") => new StudioPreflightResult(errors, warnings, summary);

        private static void RunAll(StudioHealthRunner runner)
        {
            runner.StartAll();
            while (runner.Step())
            {
            }
        }

        [Test]
        public void ChecksStartAsNotRun()
        {
            var runner = new StudioHealthRunner(new[] { new FakeCheck("a", "A", () => Result(0, 0)) });

            Assert.AreEqual(StudioHealthStatus.NotRun, runner.Entries[0].Status);
            Assert.IsFalse(runner.IsRunning);
        }

        [Test]
        public void StatusFollowsTheResult()
        {
            var runner = new StudioHealthRunner(new IStudioPreflightCheck[]
            {
                new FakeCheck("ok", "Ok", () => Result(0, 0, "fine")),
                new FakeCheck("warn", "Warn", () => Result(0, 2, "careful")),
                new FakeCheck("bad", "Bad", () => Result(3, 0, "broken"))
            });

            RunAll(runner);

            Assert.AreEqual(StudioHealthStatus.Passed, runner.Find("ok").Status);
            Assert.AreEqual(StudioHealthStatus.Warnings, runner.Find("warn").Status);
            Assert.AreEqual(StudioHealthStatus.Failed, runner.Find("bad").Status);
            Assert.AreEqual("broken", runner.Find("bad").Message);
        }

        [Test]
        public void ARunTakesOneCheckPerStep()
        {
            var a = new FakeCheck("a", "A", () => Result(0, 0));
            var b = new FakeCheck("b", "B", () => Result(0, 0));
            var runner = new StudioHealthRunner(new[] { a, b });

            runner.StartAll();
            Assert.IsTrue(runner.IsRunning);
            Assert.AreEqual(StudioHealthStatus.Running, runner.Find("b").Status);

            runner.Step();
            Assert.AreEqual(1, a.Runs);
            Assert.AreEqual(0, b.Runs);
            Assert.AreEqual(0.5f, runner.Progress, 0.001f);

            runner.Step();
            Assert.IsFalse(runner.IsRunning);
            Assert.AreEqual(1f, runner.Progress, 0.001f);
            Assert.IsFalse(runner.Step());
        }

        [Test]
        public void ACheckThatThrowsIsMarkedCrashedAndTheRunGoesOn()
        {
            var after = new FakeCheck("after", "After", () => Result(0, 0));
            var runner = new StudioHealthRunner(new IStudioPreflightCheck[]
            {
                new FakeCheck("boom", "Boom", () => throw new InvalidOperationException("nope")),
                after
            });

            LogAssert.Expect(UnityEngine.LogType.Error, new System.Text.RegularExpressions.Regex("Check 'boom' crashed"));
            LogAssert.Expect(UnityEngine.LogType.Exception, new System.Text.RegularExpressions.Regex("nope"));
            RunAll(runner);

            Assert.AreEqual(StudioHealthStatus.Crashed, runner.Find("boom").Status);
            StringAssert.Contains("nope", runner.Find("boom").Message);
            Assert.AreEqual(StudioHealthStatus.Passed, runner.Find("after").Status);
            Assert.IsFalse(runner.Summarize().IsHealthy);
        }

        [Test]
        public void CancelLeavesTheChecksThatNeverRanAsNotRun()
        {
            var runner = new StudioHealthRunner(new[]
            {
                new FakeCheck("a", "A", () => Result(0, 0)),
                new FakeCheck("b", "B", () => Result(0, 0))
            });

            runner.StartAll();
            runner.Step();
            runner.Cancel();

            Assert.IsFalse(runner.IsRunning);
            Assert.AreEqual(StudioHealthStatus.Passed, runner.Find("a").Status);
            Assert.AreEqual(StudioHealthStatus.NotRun, runner.Find("b").Status);
        }

        [Test]
        public void CancelKeepsTheOldResultOfACheckThatWasQueuedAgain()
        {
            var runner = new StudioHealthRunner(new[] { new FakeCheck("a", "A", () => Result(1, 0, "old")) });
            RunAll(runner);

            runner.Start("a");
            runner.Cancel();

            Assert.AreEqual(StudioHealthStatus.Failed, runner.Find("a").Status);
        }

        [Test]
        public void StartingOneCheckRunsOnlyThatCheck()
        {
            var a = new FakeCheck("a", "A", () => Result(0, 0));
            var b = new FakeCheck("b", "B", () => Result(0, 0));
            var runner = new StudioHealthRunner(new[] { a, b });

            Assert.IsTrue(runner.Start("b"));
            while (runner.Step())
            {
            }

            Assert.AreEqual(0, a.Runs);
            Assert.AreEqual(1, b.Runs);
            Assert.IsFalse(runner.Start("missing"));
        }

        [Test]
        public void OnlyFixableChecksWithProblemsOfferAFix()
        {
            var fixable = new FixableCheck("fix", () => Result(1, 0, "wrong"));
            var plain = new FakeCheck("plain", "Plain", () => Result(1, 0, "wrong"));
            var healthy = new FixableCheck("healthy", () => Result(0, 0));
            var runner = new StudioHealthRunner(new IStudioPreflightCheck[] { fixable, plain, healthy });

            RunAll(runner);

            Assert.IsTrue(runner.Find("fix").CanFix);
            Assert.IsFalse(runner.Find("plain").CanFix);
            Assert.IsFalse(runner.Find("healthy").CanFix);
        }

        [Test]
        public void FixAppliesTheRepairAndChecksAgain()
        {
            var fixable = new FixableCheck("fix", () => Result(0, 0, "fine now"));
            var runner = new StudioHealthRunner(new IStudioPreflightCheck[] { fixable });

            var message = runner.Fix("fix");
            while (runner.Step())
            {
            }

            Assert.AreEqual("Repaired.", message);
            Assert.AreEqual(1, fixable.Fixes);
            Assert.AreEqual(1, fixable.Runs);
            Assert.AreEqual(StudioHealthStatus.Passed, runner.Find("fix").Status);
        }

        [Test]
        public void FixOfACheckWithoutOneSaysSo()
        {
            var runner = new StudioHealthRunner(new[] { new FakeCheck("a", "A", () => Result(0, 0)) });

            StringAssert.Contains("no automatic fix", runner.Fix("a"));
        }

        [Test]
        public void SummaryCountsEachStatus()
        {
            var runner = new StudioHealthRunner(new IStudioPreflightCheck[]
            {
                new FakeCheck("ok", "Ok", () => Result(0, 0)),
                new FakeCheck("warn", "Warn", () => Result(0, 1)),
                new FakeCheck("bad", "Bad", () => Result(1, 0)),
                new FakeCheck("later", "Later", () => Result(0, 0))
            });

            runner.Start("ok");
            runner.Start("warn");
            runner.Start("bad");
            while (runner.Step())
            {
            }

            var summary = runner.Summarize();
            Assert.AreEqual(4, summary.Total);
            Assert.AreEqual(1, summary.Passed);
            Assert.AreEqual(1, summary.Warnings);
            Assert.AreEqual(1, summary.Failed);
            Assert.AreEqual(1, summary.NotRun);
            Assert.IsFalse(summary.IsHealthy);
            StringAssert.Contains("4 check(s)", summary.ToString());
        }

        [Test]
        public void WarningsDoNotMakeTheProjectUnhealthy()
        {
            var runner = new StudioHealthRunner(new[] { new FakeCheck("warn", "Warn", () => Result(0, 3)) });
            RunAll(runner);

            Assert.IsTrue(runner.Summarize().IsHealthy);
        }

        // ---- Links between checks and modules ----

        private sealed class FakeModule : IStudioModule
        {
            public FakeModule(string id, string name)
            {
                Id = id;
                DisplayName = name;
            }

            public string Id { get; }

            public string DisplayName { get; }

            public string Description => string.Empty;

            public StudioCategory Category => StudioCategory.Project;

            public void Open()
            {
            }
        }

        [Test]
        public void ACheckFindsTheModuleWhoseIdStartsWithItsOwn()
        {
            var modules = new List<IStudioModule> { new FakeModule("studio.other", "Other"), new FakeModule("studio.scenes.tools", "Scenes") };
            var check = new FakeCheck("studio.scenes", "Anything", () => Result(0, 0));

            Assert.AreSame(modules[1], StudioHealthLinks.FindModule(check, modules));
        }

        [Test]
        public void ACheckFallsBackToTheModuleWithTheSameTitle()
        {
            var modules = new List<IStudioModule> { new FakeModule("studio.rendering.tools", "Lighting and Rendering") };
            var check = new FakeCheck("studio.render-check", "lighting and rendering", () => Result(0, 0));

            Assert.AreSame(modules[0], StudioHealthLinks.FindModule(check, modules));
        }

        [Test]
        public void AnIdThatOnlySharesAPrefixIsNotAMatch()
        {
            var modules = new List<IStudioModule> { new FakeModule("studio.scenesx.tools", "Other") };
            var check = new FakeCheck("studio.scenes", "Scenes check", () => Result(0, 0));

            Assert.IsNull(StudioHealthLinks.FindModule(check, modules));
        }

        // ---- Search ----

        private static StudioSearchEntry Entry(string label, string description = "", string keywords = "", StudioSearchKind kind = StudioSearchKind.Module)
        {
            return new StudioSearchEntry(kind, label.ToLowerInvariant(), label, description, keywords);
        }

        [Test]
        public void SearchNeedsEveryWordToMatch()
        {
            var entry = Entry("Scene Loader", "Loads scenes asynchronously");

            Assert.Greater(StudioSearch.Score(entry, "scene load"), 0);
            Assert.AreEqual(0, StudioSearch.Score(entry, "scene terrain"));
        }

        [Test]
        public void SearchIgnoresCase()
        {
            Assert.Greater(StudioSearch.Score(Entry("Terrain Toolkit"), "TERRAIN"), 0);
        }

        [Test]
        public void ALabelHitBeatsADescriptionHit()
        {
            var byLabel = Entry("Audio Manager", "Plays sounds");
            var byDescription = Entry("Sound", "Part of the audio system");

            var found = StudioSearch.Filter(new[] { byDescription, byLabel }, "audio");

            Assert.AreSame(byLabel, found[0]);
        }

        [Test]
        public void TheStartOfTheLabelBeatsTheMiddle()
        {
            var start = Entry("Build Manager");
            var middle = Entry("Rebuild helper");

            var found = StudioSearch.Filter(new[] { middle, start }, "build");

            Assert.AreSame(start, found[0]);
        }

        [Test]
        public void KeywordsFindAnEntry()
        {
            var entry = Entry("Physics", string.Empty, "colliders rigidbody");

            Assert.Greater(StudioSearch.Score(entry, "rigidbody"), 0);
        }

        [Test]
        public void AnEmptyQueryListsEverythingUpToTheLimit()
        {
            var entries = Enumerable.Range(0, 10).Select(i => Entry("Item " + i)).ToList();

            Assert.AreEqual(10, StudioSearch.Filter(entries, string.Empty).Count);
            Assert.AreEqual(3, StudioSearch.Filter(entries, string.Empty, 3).Count);
        }

        [Test]
        public void EqualScoresAreOrderedByKindThenLabel()
        {
            var module = Entry("Zebra", kind: StudioSearchKind.Module);
            var setting = Entry("Alpha", kind: StudioSearchKind.Setting);
            var module2 = Entry("Apple", kind: StudioSearchKind.Module);

            var found = StudioSearch.Filter(new[] { setting, module, module2 }, string.Empty);

            CollectionAssert.AreEqual(new[] { module2, module, setting }, found);
        }
    }
}
