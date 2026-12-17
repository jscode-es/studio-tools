using System;
using System.Collections.Generic;
using Studio.Runtime.Sound;
using UnityEngine;

namespace Studio.Runtime.AnimationTools
{
    /// <summary>
    /// Plays Sound Events from the Studio Audio Manager when an animation event arrives, so a footstep or a sword swing
    /// needs no code. It only exists when the Audio Manager (com.studio.sound) is installed, and it works with the keys
    /// of <see cref="AnimationEventActions"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AnimationEventActions))]
    [AddComponentMenu("Studio/Animation/Animation Event Sound")]
    public sealed class AnimationEventSound : MonoBehaviour
    {
        [SerializeField] private List<SoundBinding> _sounds = new List<SoundBinding>();

        private AnimationEventActions _actions;

        /// <summary>The sound of one key.</summary>
        [Serializable]
        public sealed class SoundBinding
        {
            [SerializeField] private string _key = string.Empty;
            [SerializeField] private SoundEvent _sound;

            public string Key => _key;

            public SoundEvent Sound => _sound;
        }

        private void OnEnable()
        {
            _actions = GetComponent<AnimationEventActions>();
            _actions.EventFired += OnEventFired;
        }

        private void OnDisable()
        {
            if (_actions != null)
            {
                _actions.EventFired -= OnEventFired;
            }
        }

        private void OnEventFired(string key)
        {
            for (var i = 0; i < _sounds.Count; i++)
            {
                var binding = _sounds[i];
                if (binding != null && binding.Sound != null && string.Equals(binding.Key, key, StringComparison.Ordinal))
                {
                    StudioAudio.Play(binding.Sound, transform.position);
                }
            }
        }
    }
}
