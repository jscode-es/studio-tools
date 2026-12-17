using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Studio.Runtime.AnimationTools
{
    /// <summary>
    /// Turns animation events into effects without code. Add an Animation Event to a clip that calls
    /// <c>OnAnimationEvent</c> with a key as its string parameter (for example "footstep"), then list here what that
    /// key does: spawn an effect, run a UnityEvent, or (with the Audio Manager installed) play a sound through
    /// <c>AnimationEventSound</c>. It sits on the same object as the Animator, because Unity delivers animation events
    /// to the components of that object.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    [AddComponentMenu("Studio/Animation/Animation Event Actions")]
    public sealed class AnimationEventActions : MonoBehaviour
    {
        /// <summary>The function name an Animation Event must call. It receives the key as a string.</summary>
        public const string EventFunction = nameof(OnAnimationEvent);

        [SerializeField] private List<Binding> _bindings = new List<Binding>();

        private readonly HashSet<string> _warned = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>What happens when one key arrives.</summary>
        [Serializable]
        public sealed class Binding
        {
            [Tooltip("The key the Animation Event sends, for example footstep or swing.")]
            [SerializeField] private string _key = string.Empty;

            [Tooltip("An effect to spawn, for example a dust puff. Optional.")]
            [SerializeField] private GameObject _effect;

            [Tooltip("Where the effect appears. Empty means this object.")]
            [SerializeField] private Transform _anchor;

            [Tooltip("The effect becomes a child of the anchor and moves with it.")]
            [SerializeField] private bool _followAnchor;

            [Tooltip("Seconds before the effect is destroyed. 0 keeps it, for effects that destroy themselves.")]
            [SerializeField] private float _effectLifetime = 3f;

            [SerializeField] private UnityEvent _onTriggered = new UnityEvent();

            public string Key => _key;

            public GameObject Effect => _effect;

            public Transform Anchor => _anchor;

            public bool FollowAnchor => _followAnchor;

            public float EffectLifetime => _effectLifetime;

            public UnityEvent OnTriggered => _onTriggered;
        }

        /// <summary>Raised with the key of every animation event, whether or not a binding handles it. Other components, like the sound bridge, listen to this.</summary>
        public event Action<string> EventFired;

        public IReadOnlyList<Binding> Bindings => _bindings;

        /// <summary>Called by the Animation Events of the clips.</summary>
        public void OnAnimationEvent(string key)
        {
            Fire(key);
        }

        /// <summary>Runs what is bound to a key. It can also be called from code.</summary>
        public void Fire(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            var handled = false;
            for (var i = 0; i < _bindings.Count; i++)
            {
                var binding = _bindings[i];
                if (binding == null || !string.Equals(binding.Key, key, StringComparison.Ordinal))
                {
                    continue;
                }

                handled = true;
                Spawn(binding);
                binding.OnTriggered.Invoke();
            }

            var listeners = EventFired;
            if (listeners != null)
            {
                handled = true;
                listeners(key);
            }

            if (!handled)
            {
                WarnUnhandled(key);
            }
        }

        private void WarnUnhandled(string key)
        {
#if UNITY_EDITOR || DEBUG
            if (_warned.Add(key))
            {
                Debug.LogWarning("Animation Event Actions: no binding or listener for the key '" + key + "'.", this);
            }
#endif
        }

        private void Spawn(Binding binding)
        {
            if (binding.Effect == null)
            {
                return;
            }

            var anchor = binding.Anchor != null ? binding.Anchor : transform;
            var parent = binding.FollowAnchor ? anchor : null;
            var instance = Instantiate(binding.Effect, anchor.position, anchor.rotation, parent);
            if (binding.EffectLifetime > 0f)
            {
                Destroy(instance, binding.EffectLifetime);
            }
        }
    }
}
