using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.Streaming
{
    /// <summary>
    /// Per-project settings of the World Streaming editor tools, stored in <c>ProjectSettings/StudioStreaming.asset</c> so
    /// they are versioned with the project. The world itself is a normal <c>StreamingWorld</c> asset.
    /// </summary>
    [FilePath("ProjectSettings/StudioStreaming.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class StreamingEditorSettings : ScriptableSingleton<StreamingEditorSettings>
    {
        [Tooltip("The Streaming World asset the tools work on (its GUID). Empty means the first one in the project.")]
        [SerializeField]
        private string _worldGuid = string.Empty;

        [Tooltip("Check the cell scenes and the Build Settings before a build when the Build Manager is installed.")]
        [SerializeField]
        private bool _preflightEnabled = true;

        [Tooltip("Draw the cell grid in the Scene view, coloured by what is loaded.")]
        [SerializeField]
        private bool _showGridInSceneView = true;

        [Tooltip("A cell scene bigger than this, in megabytes on disk, is reported by the validator. 0 turns the check off.")]
        [Min(0f)]
        [SerializeField]
        private float _enormousMegabytes = 50f;

        [Tooltip("An object may stick out of its cell by this many metres before it is reported.")]
        [Min(0f)]
        [SerializeField]
        private float _crossingTolerance = 1f;

        [Tooltip("When splitting a scene, enable the new cell scenes in the Build Settings.")]
        [SerializeField]
        private bool _addCellsToBuild = true;

        public string WorldGuid => _worldGuid;

        public bool PreflightEnabled => _preflightEnabled;

        public bool ShowGridInSceneView => _showGridInSceneView;

        public bool AddCellsToBuild => _addCellsToBuild;

        public StreamingRules ToRules()
        {
            return new StreamingRules(_enormousMegabytes, _crossingTolerance);
        }

        public void SetWorldGuid(string guid)
        {
            _worldGuid = guid ?? string.Empty;
            SaveSettings();
        }

        public void SetShowGrid(bool value)
        {
            _showGridInSceneView = value;
            SaveSettings();
        }

        public void SetAddCellsToBuild(bool value)
        {
            _addCellsToBuild = value;
            SaveSettings();
        }

        public void SaveSettings()
        {
            Save(true);
        }
    }
}
