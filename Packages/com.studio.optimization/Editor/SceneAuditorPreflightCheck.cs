using System;
using System.Collections.Generic;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.SceneAuditor
{
    /// <summary>
    /// Audits the scenes open in the Editor before a build and compares them with the budget of the default platform.
    /// It never opens or changes scenes. Going over budget only warns, unless the settings say to stop the build.
    /// </summary>
    public sealed class SceneAuditorPreflightCheck : IStudioPreflightCheck
    {
        private const double SliceMilliseconds = 50d;

        public string Id => "studio.optimization.sceneauditor";

        public string Title => "Scene Auditor";

        public int Order => 200;

        public StudioPreflightResult Run(Action<float> reportProgress)
        {
            var settings = SceneAuditorSettings.instance;
            if (!settings.PreflightEnabled)
            {
                return new StudioPreflightResult(0, 0, "Skipped: disabled in the Scene Auditor settings.");
            }

            var scenes = SceneSnapshotCollector.GetOpenScenes();
            if (scenes.Count == 0)
            {
                return new StudioPreflightResult(0, 0, "No scene is open, so there was nothing to audit.");
            }

            var collector = new SceneSnapshotCollector(scenes);
            while (!collector.IsDone)
            {
                collector.Step(SliceMilliseconds);
                reportProgress?.Invoke(collector.Progress);
            }

            var rules = settings.ToRules(settings.FindPlatform(settings.DefaultPlatform), SceneObjectSort.Triangles);
            var report = SceneAuditAnalyzer.Analyze(collector.Snapshot, rules);

            var block = settings.BlockBuildWhenOverBudget;
            var errors = block ? report.OverCount : 0;
            var warnings = report.WarningCount + (block ? 0 : report.OverCount);

            return new StudioPreflightResult(errors, warnings, Summarize(report));
        }

        private static string Summarize(SceneAuditReport report)
        {
            var text = $"{report.SceneName} on {report.PlatformName}: {report.OverCount} over budget, {report.WarningCount} close to the limit.";

            var over = new List<string>();
            foreach (var metric in report.Metrics)
            {
                if (metric.Status == BudgetStatus.Over)
                {
                    over.Add($"{metric.Label} {SceneAuditFormat.Metric(metric)}");
                }
            }

            return over.Count == 0 ? text : text + " Over: " + string.Join("; ", over) + ".";
        }
    }
}
