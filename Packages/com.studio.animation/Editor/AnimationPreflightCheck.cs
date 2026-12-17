using System;
using System.Collections.Generic;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.AnimationTools
{
    /// <summary>
    /// Checks every Animator Controller of the project before a build. Errors are things that cannot work (a missing
    /// parameter, conditions that contradict each other); warnings are probable mistakes.
    /// </summary>
    public sealed class AnimationPreflightCheck : IStudioPreflightCheck
    {
        public string Id => "studio.animation";

        public string Title => "Animator Controllers";

        public int Order => 600;

        public StudioPreflightResult Run(Action<float> reportProgress)
        {
            var paths = ControllerScan.FindControllerPaths();
            var errors = 0;
            var warnings = 0;
            var examples = new List<string>();
            for (var i = 0; i < paths.Count; i++)
            {
                var report = ControllerScan.Check(paths[i]);
                if (report != null)
                {
                    errors += report.Count(FindingSeverity.Error);
                    warnings += report.Count(FindingSeverity.Warning);
                    if (examples.Count < 3 && report.Count(FindingSeverity.Error) > 0)
                    {
                        examples.Add(report.Name);
                    }
                }

                reportProgress?.Invoke(paths.Count == 0 ? 1f : (float)(i + 1) / paths.Count);
            }

            var summary = paths.Count + " controller(s) checked";
            if (errors == 0 && warnings == 0)
            {
                summary += ", no problems.";
            }
            else
            {
                summary += ": " + errors + " error(s), " + warnings + " warning(s)";
                summary += examples.Count > 0 ? ". Errors in " + string.Join(", ", examples) + "." : ".";
            }

            return new StudioPreflightResult(errors, warnings, summary);
        }
    }
}
