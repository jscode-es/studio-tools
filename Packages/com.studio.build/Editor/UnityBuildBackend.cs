using System;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>Runs builds through <see cref="BuildPipeline"/>.</summary>
    internal sealed class UnityBuildBackend : IBuildBackend
    {
        public void ApplyVersion(BuildPlan plan)
        {
            PlayerSettings.bundleVersion = plan.Version;

            switch (plan.Platform)
            {
                case StudioBuildPlatform.Android:
                    PlayerSettings.Android.bundleVersionCode = plan.BuildNumber;
                    break;
                case StudioBuildPlatform.iOS:
                    PlayerSettings.iOS.buildNumber = plan.BuildNumber.ToString(CultureInfo.InvariantCulture);
                    break;
                case StudioBuildPlatform.MacOS:
                    PlayerSettings.macOS.buildNumber = plan.BuildNumber.ToString(CultureInfo.InvariantCulture);
                    break;
            }
        }

        /// <summary>The sizes of the last successful build, or null when it failed or none was made yet.</summary>
        public BuildSizeReport LastSizeReport { get; private set; }

        public BuildOutcome Build(BuildPlan plan)
        {
            LastSizeReport = null;
            Directory.CreateDirectory(plan.OutputDirectory);

            var flags = BuildOptions.None;
            if (plan.DevelopmentBuild)
            {
                flags |= BuildOptions.Development;
                if (plan.ScriptDebugging)
                {
                    flags |= BuildOptions.AllowDebugging;
                }
            }

            var options = new BuildPlayerOptions
            {
                scenes = ToArray(plan.Scenes),
                locationPathName = plan.LocationPath,
                target = StudioBuildPlatforms.ToBuildTarget(plan.Platform),
                options = flags,
                extraScriptingDefines = ToArray(plan.ExtraScriptingDefines),
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            var succeeded = summary.result == BuildResult.Succeeded;
            if (succeeded)
            {
                LastSizeReport = BuildSizeCollector.Collect(report);
            }

            return new BuildOutcome
            {
                Succeeded = succeeded,
                SizeBytes = (long)summary.totalSize,
                DurationSeconds = summary.totalTime.TotalSeconds,
                WarningCount = summary.totalWarnings,
                ErrorCount = summary.totalErrors,
                Message = succeeded ? "Build succeeded." : "Unity reported the build result '" + summary.result + "'. See the Console for details.",
            };
        }

        private static string[] ToArray(System.Collections.Generic.IReadOnlyList<string> list)
        {
            var array = new string[list.Count];
            for (var i = 0; i < array.Length; i++)
            {
                array[i] = list[i];
            }

            return array;
        }
    }
}
