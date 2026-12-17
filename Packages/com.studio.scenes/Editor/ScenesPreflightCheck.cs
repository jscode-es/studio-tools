using System;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.SceneLoading
{
    /// <summary>
    /// Runs the scene validator before a build: a group that uses a scene the build does not contain would fail at runtime,
    /// so those are errors. Group ids that cannot be typed and a Bootstrap scene that is not first are warnings.
    /// </summary>
    public sealed class ScenesPreflightCheck : IStudioPreflightCheck
    {
        public string Id => "studio.scenes";

        public string Title => "Scenes";

        public int Order => 850;

        public StudioPreflightResult Run(Action<float> reportProgress)
        {
            var settings = ScenesEditorSettings.instance;
            if (!settings.PreflightEnabled)
            {
                return new StudioPreflightResult(0, 0, "Disabled in Project Settings > Studio.");
            }

            var loaderSettings = SceneProject.FindSettings();
            if (loaderSettings == null)
            {
                return new StudioPreflightResult(0, 0, "The project has no Scene Loader settings, so there is nothing to check.");
            }

            reportProgress?.Invoke(0.5f);
            var report = SceneValidator.Analyze(SceneProject.Collect(loaderSettings), settings.ToRules());
            var summary = report.Summary();
            for (var i = 0; i < report.Findings.Count; i++)
            {
                if (report.Findings[i].Severity == SceneSeverity.Error)
                {
                    summary += " First error: " + report.Findings[i].Message;
                    break;
                }
            }

            reportProgress?.Invoke(1f);
            return new StudioPreflightResult(report.Count(SceneSeverity.Error), report.Count(SceneSeverity.Warning), summary);
        }
    }
}
