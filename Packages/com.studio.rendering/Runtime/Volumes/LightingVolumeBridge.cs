using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Studio.Runtime.LightingRendering
{
    /// <summary>
    /// Lets a <see cref="LightingPresetController"/> change the post-processing of a <see cref="Volume"/>. Put it on the
    /// controller's object. When a preset has a Volume Profile it is assigned to the volume (half way through a blend);
    /// a preset without one leaves the volume as it is. It only exists when the render pipeline core package is installed.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/Lighting/Lighting Volume Bridge")]
    public sealed class LightingVolumeBridge : MonoBehaviour, ILightingPresetListener
    {
        [Tooltip("The volume that gets the preset's profile. Empty: the Volume on this object.")]
        [SerializeField]
        private Volume _volume;

        public Volume Target
        {
            get
            {
                if (_volume == null)
                {
                    _volume = GetComponent<Volume>();
                }

                return _volume;
            }
        }

        public void OnLightingPreset(LightingPreset preset, float progress, bool final)
        {
            var volume = Target;
            if (volume == null || preset == null)
            {
                return;
            }

            var profile = preset.VolumeProfile as VolumeProfile;
            if (profile == null || progress < 0.5f)
            {
                return;
            }

            if (volume.sharedProfile != profile)
            {
                volume.sharedProfile = profile;
            }
        }

        public void CollectUndoTargets(List<UnityEngine.Object> targets)
        {
            var volume = Target;
            if (volume != null)
            {
                targets.Add(volume);
            }
        }
    }
}
