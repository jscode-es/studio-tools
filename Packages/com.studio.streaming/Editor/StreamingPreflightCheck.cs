using System;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.Streaming
{
    /// <summary>
    /// Runs the streaming validator before a build: a cell scene that is missing or not in the Build Settings would fail
    /// to load in the game, so those are errors. Oversized cells and empty layers are warnings.
    /// </summary>
    public sealed class StreamingPreflightCheck : IStudioPreflightCheck, IStudioPreflightFix
    {
        public string Id => "studio.streaming";

        public string Title => "World Streaming";

        public int Order => 860;

        public string FixLabel => "Enable cell scenes in the build";

        /// <summary>Adds the cell scenes that exist to the Build Settings, or enables them when they are listed but off.</summary>
        public string Fix()
        {
            var world = StreamingProject.FindWorld();
            if (world == null)
            {
                return "The project has no Streaming World.";
            }

            var count = StreamingProject.EnableCellScenesInBuild(world);
            return count == 0 ? "Every cell scene was already enabled in the Build Settings." : "Enabled " + count + " cell scene(s) in the Build Settings.";
        }

        public StudioPreflightResult Run(Action<float> reportProgress)
        {
            var settings = StreamingEditorSettings.instance;
            if (!settings.PreflightEnabled)
            {
                return new StudioPreflightResult(0, 0, "Disabled in Project Settings > Studio.");
            }

            var world = StreamingProject.FindWorld();
            if (world == null)
            {
                return new StudioPreflightResult(0, 0, "The project has no Streaming World, so there is nothing to check.");
            }

            reportProgress?.Invoke(0.5f);
            var report = StreamingValidator.Analyze(StreamingProject.Collect(world, false), settings.ToRules());
            var summary = report.Summary();
            for (var i = 0; i < report.Findings.Count; i++)
            {
                if (report.Findings[i].Severity == StreamingSeverity.Error)
                {
                    summary += " First error: " + report.Findings[i].Message;
                    break;
                }
            }

            reportProgress?.Invoke(1f);
            return new StudioPreflightResult(report.Count(StreamingSeverity.Error), report.Count(StreamingSeverity.Warning), summary);
        }
    }
}
