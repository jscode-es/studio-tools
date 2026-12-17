using System;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>
    /// Runs the physics validator on the open scenes before a build and, when a layer preset is set, compares the project's
    /// layers and collision matrix with it. Errors are set-ups Unity does not simulate; warnings are probable mistakes.
    /// </summary>
    public sealed class PhysicsPreflightCheck : IStudioPreflightCheck
    {
        public string Id => "studio.physics";

        public string Title => "Physics";

        public int Order => 800;

        public StudioPreflightResult Run(Action<float> reportProgress)
        {
            var settings = PhysicsSettings.instance;
            if (!settings.PreflightEnabled)
            {
                return new StudioPreflightResult(0, 0, "Disabled in Project Settings > Studio.");
            }

            var report = PhysicsScan.RunNow(settings.ToRules(), reportProgress);
            var errors = report.Count(PhysicsSeverity.Error);
            var warnings = report.Count(PhysicsSeverity.Warning);
            var summary = "Open scenes: " + report.Summary();

            for (var i = 0; i < report.Findings.Count; i++)
            {
                if (report.Findings[i].Severity == PhysicsSeverity.Error)
                {
                    summary += " First error: " + report.Findings[i].Message;
                    break;
                }
            }

            if (settings.PreflightChecksLayerPreset && settings.LayerPreset != null)
            {
                var plan = PhysicsProjectSettings.Plan(settings.LayerPreset.ToData());
                if (plan.HasChanges)
                {
                    warnings++;
                    summary += " The project's layers or collision matrix differ from '" + settings.LayerPreset.name + "' ("
                               + plan.Layers.Count + " layer(s), " + plan.Matrix.Count + " pair(s)).";
                }
            }

            return new StudioPreflightResult(errors, warnings, summary);
        }
    }
}
