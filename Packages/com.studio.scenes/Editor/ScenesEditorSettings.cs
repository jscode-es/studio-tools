using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.SceneLoading
{
    /// <summary>
    /// Per-project settings of the Scene Loader's editor tools, stored in <c>ProjectSettings/StudioScenes.asset</c> so they
    /// are versioned with the project. The scenes themselves live in the Scene Loader settings asset, which is part of builds.
    /// </summary>
    [FilePath("ProjectSettings/StudioScenes.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class ScenesEditorSettings : ScriptableSingleton<ScenesEditorSettings>
    {
        [Tooltip("Pressing Play always starts the Bootstrap scene first, which then loads the scene you were editing.")]
        [SerializeField]
        private bool _playFromBootstrap = true;

        [Tooltip("Check the scenes and the Build Settings before a build when the Build Manager is installed.")]
        [SerializeField]
        private bool _preflightEnabled = true;

        [Tooltip("In the validator, mention scenes that no group uses. Off by default: test scenes are normal.")]
        [SerializeField]
        private bool _reportUngroupedScenes;

        public bool PlayFromBootstrap => _playFromBootstrap;

        public bool PreflightEnabled => _preflightEnabled;

        public SceneRules ToRules()
        {
            return new SceneRules(_reportUngroupedScenes);
        }

        public void SetPlayFromBootstrap(bool value)
        {
            _playFromBootstrap = value;
            SaveSettings();
        }

        public void SaveSettings()
        {
            Save(true);
        }
    }
}
