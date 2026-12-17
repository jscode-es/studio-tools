using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>Everything decided about one build before Unity is asked to run it.</summary>
    public sealed class BuildPlan
    {
        public BuildPlan(
            string profileName,
            StudioBuildPlatform platform,
            string version,
            int buildNumber,
            string outputDirectory,
            string locationPath,
            IReadOnlyList<string> scenes,
            IReadOnlyList<string> extraScriptingDefines,
            bool developmentBuild,
            bool scriptDebugging)
        {
            ProfileName = profileName;
            Platform = platform;
            Version = version;
            BuildNumber = buildNumber;
            OutputDirectory = outputDirectory;
            LocationPath = locationPath;
            Scenes = scenes ?? Array.Empty<string>();
            ExtraScriptingDefines = extraScriptingDefines ?? Array.Empty<string>();
            DevelopmentBuild = developmentBuild;
            ScriptDebugging = scriptDebugging && developmentBuild;
        }

        public string ProfileName { get; }

        public StudioBuildPlatform Platform { get; }

        /// <summary>Normalized <c>major.minor.patch</c>.</summary>
        public string Version { get; }

        public int BuildNumber { get; }

        /// <summary>Absolute folder that will hold the build. Never an existing folder.</summary>
        public string OutputDirectory { get; }

        /// <summary>Absolute path given to Unity: a file or bundle inside <see cref="OutputDirectory"/>, or the folder itself.</summary>
        public string LocationPath { get; }

        public IReadOnlyList<string> Scenes { get; }

        public IReadOnlyList<string> ExtraScriptingDefines { get; }

        public bool DevelopmentBuild { get; }

        public bool ScriptDebugging { get; }
    }

    /// <summary>A plan, or the reasons no plan could be made.</summary>
    public sealed class BuildPlanResult
    {
        private BuildPlanResult(BuildPlan plan, IReadOnlyList<string> errors)
        {
            Plan = plan;
            Errors = errors;
        }

        /// <summary>The plan, or null when <see cref="Errors"/> is not empty.</summary>
        public BuildPlan Plan { get; }

        public IReadOnlyList<string> Errors { get; }

        public static BuildPlanResult Success(BuildPlan plan) => new BuildPlanResult(plan, Array.Empty<string>());

        public static BuildPlanResult Failure(IReadOnlyList<string> errors) => new BuildPlanResult(null, errors);
    }

    /// <summary>Facts the planner needs. Plain data so the planner can be tested without Unity.</summary>
    public sealed class BuildPlanInput
    {
        public StudioBuildProfile Profile { get; set; }

        /// <summary>The product version, usually <c>PlayerSettings.bundleVersion</c>.</summary>
        public string Version { get; set; }

        public int BuildNumber { get; set; }

        public string ProductName { get; set; }

        /// <summary>Absolute path of the Unity project folder.</summary>
        public string ProjectRoot { get; set; }

        /// <summary>Output folder relative to the project, for example <c>Builds</c>.</summary>
        public string OutputRoot { get; set; }

        /// <summary>Scenes enabled in Build Settings, as asset paths.</summary>
        public IReadOnlyList<string> BuildSettingsScenes { get; set; }

        /// <summary>True when Android builds an app bundle (.aab) instead of an .apk.</summary>
        public bool AndroidAppBundle { get; set; }

        /// <summary>Tells whether an absolute path already exists on disk.</summary>
        public Func<string, bool> PathExists { get; set; }

        /// <summary>Tells whether a scene asset path exists in the project.</summary>
        public Func<string, bool> SceneExists { get; set; }
    }
}
