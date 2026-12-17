using System;
using Studio.Editor.Core;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>
    /// Entry point for automated builds. Example:
    /// <c>Unity -batchmode -quit -projectPath . -executeMethod Studio.Editor.Modules.BuildManager.BuildCommandLine.Build -studioProfile "Windows Release"</c>.
    /// Exit code 0 means the build succeeded; 1 means it failed or was stopped; 2 means the command line was wrong.
    /// </summary>
    public static class BuildCommandLine
    {
        public const int ExitSucceeded = 0;
        public const int ExitBuildFailed = 1;
        public const int ExitBadArguments = 2;

        public static void Build()
        {
            EditorApplication.Exit(Execute(Environment.GetCommandLineArgs()));
        }

        private static int Execute(string[] args)
        {
            if (!BuildCommandLineArgs.TryGetProfileName(args, out var profileName))
            {
                StudioLog.Error($"Missing profile. Pass {BuildCommandLineArgs.ProfileArgument} \"<profile name>\".");
                return ExitBadArguments;
            }

            var profile = BuildManagerSettings.instance.FindProfile(profileName);
            if (profile == null)
            {
                StudioLog.Error($"There is no build profile named '{profileName}'.");
                return ExitBadArguments;
            }

            var report = BuildService.Run(profile, !Application.isBatchMode);
            return report.Succeeded ? ExitSucceeded : ExitBuildFailed;
        }
    }
}
