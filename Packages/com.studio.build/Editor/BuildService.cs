using System;
using System.Collections.Generic;
using System.IO;
using Studio.Editor.Core;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>
    /// Runs a build profile against the open project: plans it, runs the pre-build checks and the build,
    /// writes the report and advances the build counter. Used by the window and the command line.
    /// </summary>
    internal static class BuildService
    {
        /// <param name="showProgress">Show the editor progress bar. Off in batch mode.</param>
        internal static BuildReportData Run(StudioBuildProfile profile, bool showProgress)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            var settings = BuildManagerSettings.instance;
            var planned = BuildPlanner.Create(CreateInput(profile, settings));

            BuildReportData report;
            if (planned.Plan == null)
            {
                report = BuildReportData.ForInvalidProfile(profile, planned.Errors, DateTime.UtcNow);
            }
            else
            {
                var checks = profile.RunPreflightChecks ? StudioPreflightChecks.Discover() : new List<IStudioPreflightCheck>();
                var runner = new BuildRunner(new UnityBuildBackend(), checks, () => DateTime.UtcNow);

                Action<string, float> progress = null;
                if (showProgress)
                {
                    progress = (message, value) => EditorUtility.DisplayProgressBar("Studio Build Manager", message, value);
                }

                try
                {
                    report = runner.Run(planned.Plan, profile.RunPreflightChecks, progress);
                }
                finally
                {
                    if (showProgress)
                    {
                        EditorUtility.ClearProgressBar();
                    }
                }

                WriteReportFile(planned.Plan, report);

                if (report.Succeeded && profile.AutoIncrementBuildNumber)
                {
                    settings.CommitBuildNumber(planned.Plan.BuildNumber);
                }
            }

            BuildHistoryStore.Append(report);
            Log(report);
            return report;
        }

        private static BuildPlanInput CreateInput(StudioBuildProfile profile, BuildManagerSettings settings)
        {
            var scenes = new List<string>();
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    scenes.Add(scene.path);
                }
            }

            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return new BuildPlanInput
            {
                Profile = profile,
                Version = PlayerSettings.bundleVersion,
                BuildNumber = settings.NextBuildNumber,
                ProductName = PlayerSettings.productName,
                ProjectRoot = projectRoot,
                OutputRoot = settings.OutputRoot,
                BuildSettingsScenes = scenes,
                AndroidAppBundle = EditorUserBuildSettings.buildAppBundle,
                PathExists = path => Directory.Exists(path) || File.Exists(path),
                SceneExists = path => File.Exists(Path.Combine(projectRoot, path)),
            };
        }

        private static void WriteReportFile(BuildPlan plan, BuildReportData report)
        {
            if (!Directory.Exists(plan.OutputDirectory))
            {
                return;
            }

            try
            {
                File.WriteAllText(Path.Combine(plan.OutputDirectory, BuildReportData.FileName), JsonUtility.ToJson(report, true));
            }
            catch (IOException exception)
            {
                StudioLog.Warning("The build report could not be written: " + exception.Message);
            }
        }

        private static void Log(BuildReportData report)
        {
            var summary = $"Build '{report.profileName}' {report.status.ToLowerInvariant()}. {report.message}";
            if (report.Succeeded)
            {
                StudioLog.Info($"{summary} {BuildReportFormat.Size(report.sizeBytes)} in {BuildReportFormat.Duration(report.durationSeconds)}, {report.warningCount} warning(s). Output: {report.outputPath}");
            }
            else
            {
                StudioLog.Error(summary);
            }
        }
    }
}
