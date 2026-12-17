using System;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>
    /// Runs the render validator on the open scenes before a build. Errors (pink materials) are things that cannot be
    /// right; warnings (Built-in shaders, empty slots, scenes that need a bake) are probable mistakes.
    /// </summary>
    public sealed class RenderingPreflightCheck : IStudioPreflightCheck
    {
        public string Id => "studio.rendering";

        public string Title => "Lighting and rendering";

        public int Order => 700;

        public StudioPreflightResult Run(Action<float> reportProgress)
        {
            var settings = RenderingSettings.instance;
            if (!settings.PreflightEnabled)
            {
                return new StudioPreflightResult(0, 0, "Disabled in Project Settings > Studio.");
            }

            var report = RenderScan.RunNow(settings.PreflightIncludeProjectMaterials, settings.ToRules(), reportProgress);
            var errors = report.Count(RenderSeverity.Error);
            var warnings = report.Count(RenderSeverity.Warning);
            var summary = "Open scenes: " + report.Summary();
            for (var i = 0; i < report.Findings.Count; i++)
            {
                if (report.Findings[i].Severity == RenderSeverity.Error)
                {
                    summary += " First error: " + report.Findings[i].Message;
                    break;
                }
            }

            return new StudioPreflightResult(errors, warnings, summary);
        }
    }
}
