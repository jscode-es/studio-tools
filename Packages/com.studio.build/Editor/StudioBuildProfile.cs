using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>
    /// A named way of building the game: platform, scenes, scripting defines and options.
    /// Named <c>StudioBuildProfile</c> so it never clashes with Unity's own <c>BuildProfile</c>.
    /// </summary>
    [Serializable]
    public sealed class StudioBuildProfile
    {
        [Tooltip("Name shown in the Build Manager and used to start the profile from the command line.")]
        [SerializeField]
        private string _name = "New profile";

        [SerializeField]
        private StudioBuildPlatform _platform = StudioBuildPlatform.Windows64;

        [Tooltip("Build the scenes that are enabled in File > Build Profiles (Build Settings). Turn off to list scenes for this profile only.")]
        [SerializeField]
        private bool _useBuildSettingsScenes = true;

        [Tooltip("Scene asset paths, for example Assets/_Project/Scenes/Main.unity.")]
        [SerializeField]
        private List<string> _scenes = new List<string>();

        [Tooltip("Extra scripting defines for this build only, separated by ';'. Project settings are not modified.")]
        [SerializeField]
        private string _scriptingDefines = string.Empty;

        [SerializeField]
        private bool _developmentBuild;

        [Tooltip("Allow attaching a script debugger. Only applies to development builds.")]
        [SerializeField]
        private bool _scriptDebugging;

        [Tooltip("Use the next build number for this build and advance the counter when it succeeds.")]
        [SerializeField]
        private bool _autoIncrementBuildNumber = true;

        [Tooltip("Run the pre-build checks (for example the Asset Validator) and stop the build if one finds errors.")]
        [SerializeField]
        private bool _runPreflightChecks = true;

        public StudioBuildProfile()
        {
        }

        public StudioBuildProfile(string name, StudioBuildPlatform platform, bool developmentBuild, bool runPreflightChecks)
        {
            _name = name;
            _platform = platform;
            _developmentBuild = developmentBuild;
            _scriptDebugging = developmentBuild;
            _runPreflightChecks = runPreflightChecks;
        }

        public string Name => _name ?? string.Empty;

        public StudioBuildPlatform Platform => _platform;

        public bool UseBuildSettingsScenes => _useBuildSettingsScenes;

        public IReadOnlyList<string> Scenes => _scenes;

        public string ScriptingDefines => _scriptingDefines ?? string.Empty;

        public bool DevelopmentBuild => _developmentBuild;

        public bool ScriptDebugging => _scriptDebugging;

        public bool AutoIncrementBuildNumber => _autoIncrementBuildNumber;

        public bool RunPreflightChecks => _runPreflightChecks;

        /// <summary>Independent copy with a new name.</summary>
        public StudioBuildProfile CloneAs(string newName)
        {
            return new StudioBuildProfile
            {
                _name = newName,
                _platform = _platform,
                _useBuildSettingsScenes = _useBuildSettingsScenes,
                _scenes = new List<string>(_scenes),
                _scriptingDefines = _scriptingDefines,
                _developmentBuild = _developmentBuild,
                _scriptDebugging = _scriptDebugging,
                _autoIncrementBuildNumber = _autoIncrementBuildNumber,
                _runPreflightChecks = _runPreflightChecks,
            };
        }
    }
}
