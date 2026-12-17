using System;
using System.Collections.Generic;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>What Unity reported after building.</summary>
    public sealed class BuildOutcome
    {
        public bool Succeeded { get; set; }

        public long SizeBytes { get; set; }

        public double DurationSeconds { get; set; }

        public int WarningCount { get; set; }

        public int ErrorCount { get; set; }

        public string Message { get; set; }
    }

    /// <summary>The part of a build that talks to Unity. Faked in tests.</summary>
    public interface IBuildBackend
    {
        /// <summary>Writes the version and build number into the player settings.</summary>
        void ApplyVersion(BuildPlan plan);

        /// <summary>Builds the player. Blocks until the build ends.</summary>
        BuildOutcome Build(BuildPlan plan);
    }

    /// <summary>
    /// Runs one planned build: pre-build checks first, then the build, and produces the report.
    /// It never throws for a failed check or build; the outcome is in <see cref="BuildReportData.status"/>.
    /// </summary>
    public sealed class BuildRunner
    {
        private readonly IBuildBackend _backend;
        private readonly IReadOnlyList<IStudioPreflightCheck> _checks;
        private readonly Func<DateTime> _utcNow;

        public BuildRunner(IBuildBackend backend, IReadOnlyList<IStudioPreflightCheck> checks, Func<DateTime> utcNow)
        {
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
            _checks = checks ?? Array.Empty<IStudioPreflightCheck>();
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        /// <param name="runPreflight">When false the pre-build checks are skipped.</param>
        /// <param name="progress">Optional callback with a message and a value between 0 and 1.</param>
        public BuildReportData Run(BuildPlan plan, bool runPreflight, Action<string, float> progress = null)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            var report = BuildReportData.ForPlan(plan);

            if (runPreflight && !RunPreflight(report, progress))
            {
                return Finish(report, BuildStatus.Blocked);
            }

            try
            {
                progress?.Invoke("Applying version " + plan.Version, 0.5f);
                _backend.ApplyVersion(plan);

                progress?.Invoke("Building " + plan.ProfileName, 0.6f);
                var outcome = _backend.Build(plan);

                report.sizeBytes = outcome.SizeBytes;
                report.durationSeconds = outcome.DurationSeconds;
                report.warningCount = outcome.WarningCount;
                report.errorCount = outcome.ErrorCount;
                report.message = outcome.Message ?? string.Empty;
                return Finish(report, outcome.Succeeded ? BuildStatus.Succeeded : BuildStatus.Failed);
            }
            catch (Exception exception)
            {
                report.message = "The build threw an exception: " + exception.Message;
                return Finish(report, BuildStatus.Failed);
            }
        }

        /// <summary>Runs every check, even after a failure, so the report lists all of them. Returns false when a check failed.</summary>
        private bool RunPreflight(BuildReportData report, Action<string, float> progress)
        {
            var failed = 0;
            for (var i = 0; i < _checks.Count; i++)
            {
                var check = _checks[i];
                var from = 0.5f * i / _checks.Count;
                var span = 0.5f / _checks.Count;
                progress?.Invoke("Checking: " + check.Title, from);

                StudioPreflightResult result;
                try
                {
                    result = check.Run(value => progress?.Invoke("Checking: " + check.Title, from + span * Clamp01(value)));
                }
                catch (Exception exception)
                {
                    result = new StudioPreflightResult(1, 0, "The check could not run: " + exception.Message);
                }

                report.preflight.Add(new PreflightReportEntry
                {
                    title = check.Title,
                    errors = result.ErrorCount,
                    warnings = result.WarningCount,
                    summary = result.Summary,
                });

                if (!result.Passed)
                {
                    failed++;
                }
            }

            if (failed > 0)
            {
                report.message = failed == 1
                    ? "The build was stopped by 1 failed pre-build check."
                    : $"The build was stopped by {failed} failed pre-build checks.";
            }

            return failed == 0;
        }

        private BuildReportData Finish(BuildReportData report, string status)
        {
            report.status = status;
            if (status == BuildStatus.Succeeded && string.IsNullOrEmpty(report.message))
            {
                report.message = "Build succeeded.";
            }

            report.finishedUtc = BuildReportData.FormatUtc(_utcNow());
            return report;
        }

        private static float Clamp01(float value) => value < 0f ? 0f : (value > 1f ? 1f : value);
    }
}
