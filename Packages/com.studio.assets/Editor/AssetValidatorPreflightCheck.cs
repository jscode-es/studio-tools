using System;
using System.IO;
using Studio.Editor.Core;
using UnityEngine;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>
    /// Runs the Asset Validator over the whole project before a build. Errors stop the build;
    /// warnings and info findings are only counted.
    /// </summary>
    public sealed class AssetValidatorPreflightCheck : IStudioPreflightCheck
    {
        private const double SliceMilliseconds = 50d;

        public string Id => "studio.assets.validator";

        public string Title => "Asset Validator";

        public int Order => 100;

        public StudioPreflightResult Run(Action<float> reportProgress)
        {
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var paths = ProjectAssetEnumerator.EnumerateAssets(projectRoot, "Assets");
            var rootEntries = ProjectAssetEnumerator.GetVisibleEntryNames(Path.Combine(projectRoot, "Assets"));
            var run = new AssetValidationRun(paths, rootEntries, AssetValidatorSettings.instance.ToRules(), new UnityAssetSource());

            while (!run.IsDone)
            {
                run.Step(SliceMilliseconds);
                reportProgress?.Invoke(run.Progress);
            }

            var errors = 0;
            var warnings = 0;
            foreach (var issue in run.Issues)
            {
                if (issue.Severity == IssueSeverity.Error)
                {
                    errors++;
                }
                else if (issue.Severity == IssueSeverity.Warning)
                {
                    warnings++;
                }
            }

            return new StudioPreflightResult(errors, warnings, $"{run.Total} assets checked: {errors} error(s), {warnings} warning(s).");
        }
    }
}
