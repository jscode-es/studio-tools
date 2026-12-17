using System;
using System.Collections.Generic;
using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.BuildManager.Tests
{
    public sealed class BuildRunnerTests
    {
        private sealed class FakeBackend : IBuildBackend
        {
            public int ApplyCount;
            public int BuildCount;
            public BuildOutcome Outcome = new BuildOutcome { Succeeded = true, SizeBytes = 2048, DurationSeconds = 12.5, WarningCount = 3 };
            public Exception ThrowOnBuild;

            public void ApplyVersion(BuildPlan plan) => ApplyCount++;

            public BuildOutcome Build(BuildPlan plan)
            {
                BuildCount++;
                if (ThrowOnBuild != null)
                {
                    throw ThrowOnBuild;
                }

                return Outcome;
            }
        }

        private sealed class FakeCheck : IStudioPreflightCheck
        {
            private readonly StudioPreflightResult _result;
            private readonly Exception _throw;

            public FakeCheck(string title, StudioPreflightResult result, Exception toThrow = null)
            {
                Title = title;
                _result = result;
                _throw = toThrow;
            }

            public string Id => Title;

            public string Title { get; }

            public int Order => 0;

            public int RunCount { get; private set; }

            public StudioPreflightResult Run(Action<float> reportProgress)
            {
                RunCount++;
                reportProgress?.Invoke(0.5f);
                if (_throw != null)
                {
                    throw _throw;
                }

                return _result;
            }
        }

        private static readonly DateTime s_now = new DateTime(2026, 12, 17, 10, 30, 0, DateTimeKind.Utc);

        private static BuildPlan CreatePlan()
        {
            return new BuildPlan(
                "Windows Release",
                StudioBuildPlatform.Windows64,
                "1.2.3",
                7,
                "C:/Game/Builds/Windows/1.2.3-b7",
                "C:/Game/Builds/Windows/1.2.3-b7/Game.exe",
                new[] { "Assets/Main.unity" },
                new string[0],
                false,
                false);
        }

        private static BuildRunner CreateRunner(IBuildBackend backend, params IStudioPreflightCheck[] checks)
        {
            return new BuildRunner(backend, checks, () => s_now);
        }

        [Test]
        public void Run_Success_FillsReportFromOutcome()
        {
            var backend = new FakeBackend();

            var report = CreateRunner(backend).Run(CreatePlan(), false);

            Assert.AreEqual(BuildStatus.Succeeded, report.status);
            Assert.IsTrue(report.Succeeded);
            Assert.AreEqual("Windows Release", report.profileName);
            Assert.AreEqual("Windows64", report.platform);
            Assert.AreEqual("1.2.3", report.version);
            Assert.AreEqual(7, report.buildNumber);
            Assert.AreEqual(2048, report.sizeBytes);
            Assert.AreEqual(12.5, report.durationSeconds, 0.0001);
            Assert.AreEqual(3, report.warningCount);
            Assert.AreEqual("2026-12-17T10:30:00Z", report.finishedUtc);
            Assert.AreEqual("Build succeeded.", report.message);
            Assert.AreEqual(1, backend.ApplyCount);
            Assert.AreEqual(1, backend.BuildCount);
        }

        [Test]
        public void Run_FailedBuild_ReportsFailure()
        {
            var backend = new FakeBackend { Outcome = new BuildOutcome { Succeeded = false, ErrorCount = 2, Message = "Compile errors." } };

            var report = CreateRunner(backend).Run(CreatePlan(), false);

            Assert.AreEqual(BuildStatus.Failed, report.status);
            Assert.AreEqual(2, report.errorCount);
            Assert.AreEqual("Compile errors.", report.message);
        }

        [Test]
        public void Run_BackendThrows_ReportsFailureInsteadOfThrowing()
        {
            var backend = new FakeBackend { ThrowOnBuild = new InvalidOperationException("disk full") };

            var report = CreateRunner(backend).Run(CreatePlan(), false);

            Assert.AreEqual(BuildStatus.Failed, report.status);
            StringAssert.Contains("disk full", report.message);
        }

        [Test]
        public void Run_FailedCheck_BlocksTheBuild()
        {
            var backend = new FakeBackend();
            var failing = new FakeCheck("Asset Validator", new StudioPreflightResult(4, 1, "4 errors"));

            var report = CreateRunner(backend, failing).Run(CreatePlan(), true);

            Assert.AreEqual(BuildStatus.Blocked, report.status);
            Assert.AreEqual(0, backend.BuildCount);
            Assert.AreEqual(0, backend.ApplyCount);
            Assert.AreEqual(1, report.preflight.Count);
            Assert.AreEqual("Asset Validator", report.preflight[0].title);
            Assert.AreEqual(4, report.preflight[0].errors);
            StringAssert.Contains("1 failed pre-build check", report.message);
        }

        [Test]
        public void Run_AllChecksRunEvenAfterOneFails()
        {
            var first = new FakeCheck("A", new StudioPreflightResult(1, 0, "bad"));
            var second = new FakeCheck("B", new StudioPreflightResult(1, 0, "bad"));

            var report = CreateRunner(new FakeBackend(), first, second).Run(CreatePlan(), true);

            Assert.AreEqual(1, first.RunCount);
            Assert.AreEqual(1, second.RunCount);
            Assert.AreEqual(2, report.preflight.Count);
            StringAssert.Contains("2 failed pre-build checks", report.message);
        }

        [Test]
        public void Run_PassingChecksWithWarnings_DoNotBlock()
        {
            var backend = new FakeBackend();
            var check = new FakeCheck("Asset Validator", new StudioPreflightResult(0, 5, "5 warnings"));

            var report = CreateRunner(backend, check).Run(CreatePlan(), true);

            Assert.AreEqual(BuildStatus.Succeeded, report.status);
            Assert.AreEqual(1, backend.BuildCount);
            Assert.AreEqual(5, report.preflight[0].warnings);
        }

        [Test]
        public void Run_CheckThatThrows_BlocksTheBuild()
        {
            var backend = new FakeBackend();
            var check = new FakeCheck("Broken", null, new InvalidOperationException("boom"));

            var report = CreateRunner(backend, check).Run(CreatePlan(), true);

            Assert.AreEqual(BuildStatus.Blocked, report.status);
            Assert.AreEqual(0, backend.BuildCount);
            StringAssert.Contains("boom", report.preflight[0].summary);
        }

        [Test]
        public void Run_PreflightDisabled_SkipsChecks()
        {
            var backend = new FakeBackend();
            var check = new FakeCheck("Asset Validator", new StudioPreflightResult(9, 0, "bad"));

            var report = CreateRunner(backend, check).Run(CreatePlan(), false);

            Assert.AreEqual(BuildStatus.Succeeded, report.status);
            Assert.AreEqual(0, check.RunCount);
            Assert.AreEqual(0, report.preflight.Count);
        }

        [Test]
        public void Run_ReportsProgressWithinZeroAndOne()
        {
            var values = new List<float>();
            var check = new FakeCheck("Asset Validator", new StudioPreflightResult(0, 0, "ok"));

            CreateRunner(new FakeBackend(), check).Run(CreatePlan(), true, (_, value) => values.Add(value));

            Assert.IsNotEmpty(values);
            foreach (var value in values)
            {
                Assert.GreaterOrEqual(value, 0f);
                Assert.LessOrEqual(value, 1f);
            }
        }

        [Test]
        public void Constructor_NullBackend_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new BuildRunner(null, null, null));
        }

        [Test]
        public void ForInvalidProfile_IsBlockedAndKeepsTheReasons()
        {
            var profile = new StudioBuildProfile("Broken", StudioBuildPlatform.WebGL, false, false);

            var report = BuildReportData.ForInvalidProfile(profile, new[] { "No scenes.", "Bad version." }, s_now);

            Assert.AreEqual(BuildStatus.Blocked, report.status);
            Assert.AreEqual("WebGL", report.platform);
            Assert.AreEqual("No scenes. Bad version.", report.message);
            Assert.AreEqual("2026-12-17T10:30:00Z", report.finishedUtc);
        }
    }
}
