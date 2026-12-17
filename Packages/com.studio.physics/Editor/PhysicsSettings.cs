using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>
    /// Per-project settings of the Physics tools, stored in <c>ProjectSettings/StudioPhysics.asset</c> so they are
    /// versioned with the project and shared by the whole team.
    /// </summary>
    [FilePath("ProjectSettings/StudioPhysics.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class PhysicsSettings : ScriptableSingleton<PhysicsSettings>
    {
        [Tooltip("The studio's layers and collision matrix. The window previews it and applies it to the project; the pre-build check warns when the project differs.")]
        [SerializeField]
        private PhysicsLayerPreset _layerPreset;

        [Tooltip("A Rigidbody that moves and weighs less than this is flagged. 0 disables the check.")]
        [Min(0f)]
        [SerializeField]
        private float _minMass = 0.01f;

        [Tooltip("A Rigidbody that moves and weighs more than this is flagged. 0 disables the check.")]
        [Min(0f)]
        [SerializeField]
        private float _maxMass = 10000f;

        [Tooltip("Mention every trigger that has no Rigidbody of its own. Off by default: static triggers are normal.")]
        [SerializeField]
        private bool _reportTriggersWithoutBody;

        [Tooltip("Check the open scenes before a build when the Build Manager is installed.")]
        [SerializeField]
        private bool _preflightEnabled = true;

        [Tooltip("In that check, warn when the project's layers or collision matrix differ from the layer preset.")]
        [SerializeField]
        private bool _preflightChecksLayerPreset = true;

        public PhysicsLayerPreset LayerPreset => _layerPreset;

        public bool PreflightEnabled => _preflightEnabled;

        public bool PreflightChecksLayerPreset => _preflightChecksLayerPreset;

        public PhysicsRules ToRules()
        {
            return new PhysicsRules(_minMass, _maxMass, _reportTriggersWithoutBody);
        }

        public void SetLayerPreset(PhysicsLayerPreset preset)
        {
            _layerPreset = preset;
            SaveSettings();
        }

        public void SaveSettings()
        {
            Save(true);
        }
    }
}
