using UnityEngine;

namespace Studio.Runtime.LightingRendering
{
    /// <summary>
    /// A lighting look saved as an asset: day, night, interior and so on. It holds a <see cref="LightingState"/> and, as
    /// an option, a post-processing volume profile. The profile is stored as a plain <see cref="ScriptableObject"/> so
    /// this asset never needs the render pipeline package; <c>LightingVolumeBridge</c> turns it into a profile when the
    /// pipeline is installed.
    /// </summary>
    [CreateAssetMenu(fileName = "LightingPreset", menuName = "Studio/Lighting Preset")]
    public sealed class LightingPreset : ScriptableObject
    {
        [Tooltip("What this look is for. Shown in the Studio window.")]
        [TextArea(1, 3)]
        [SerializeField]
        private string _description = string.Empty;

        [SerializeField]
        private LightingState _state = new LightingState();

        [Tooltip("Optional Volume Profile (post-processing). Empty keeps the scene's volume as it is.")]
        [SerializeField]
        private ScriptableObject _volumeProfile;

        public string Description => _description;

        public LightingState State => _state;

        public ScriptableObject VolumeProfile => _volumeProfile;

        /// <summary>Replaces the stored look. Used by the editor when a preset is captured from a scene.</summary>
        public void Set(LightingState state, ScriptableObject volumeProfile, string description)
        {
            _state = state ?? new LightingState();
            _volumeProfile = volumeProfile;
            _description = description ?? string.Empty;
        }
    }
}
