using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Studio.Runtime.LightingRendering
{
    /// <summary>
    /// Switches the scene between <see cref="LightingPreset"/> assets, instantly or blended over time, for example for a
    /// day and night cycle. It needs no code: call <see cref="BlendTo(string, float)"/> from a UnityEvent, a timeline
    /// signal or any script. The sun light is the one set here, the scene's sun, or the first directional light.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/Lighting/Lighting Preset Controller")]
    public sealed class LightingPresetController : MonoBehaviour
    {
        [Tooltip("The presets this scene can switch between.")]
        [SerializeField]
        private List<LightingPreset> _presets = new List<LightingPreset>();

        [Tooltip("Preset applied when the scene starts.")]
        [SerializeField]
        private LightingPreset _startPreset;

        [SerializeField]
        private bool _applyOnStart = true;

        [Tooltip("The main light the presets drive. Empty: the scene's sun, or the first directional light.")]
        [SerializeField]
        private Light _sun;

        [Tooltip("Seconds a blend takes when the caller does not say.")]
        [Min(0f)]
        [SerializeField]
        private float _defaultBlendSeconds = 2f;

        [SerializeField]
        private bool _useUnscaledTime;

        private readonly List<ILightingPresetListener> _listeners = new List<ILightingPresetListener>();
        private LightingPreset _current;
        private LightingPreset _target;
        private LightingState _from;
        private float _elapsed;
        private float _duration;
        private bool _blending;

        /// <summary>Raised once a preset is fully applied.</summary>
        public event Action<LightingPreset> PresetChanged;

        public IReadOnlyList<LightingPreset> Presets => _presets;

        public LightingPreset Current => _current;

        public bool IsBlending => _blending;

        private void OnEnable()
        {
            _listeners.Clear();
            GetComponents(_listeners);
        }

        private void Start()
        {
            if (_applyOnStart && _startPreset != null)
            {
                Apply(_startPreset);
            }
        }

        private void Update()
        {
            if (!_blending)
            {
                return;
            }

            _elapsed += _useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            var progress = _duration <= 0f ? 1f : Mathf.Clamp01(_elapsed / _duration);
            if (progress >= 1f)
            {
                Finish(_target);
                return;
            }

            var blended = LightingState.Lerp(_from, _target.State, progress);
            blended.ApplyTo(ResolveSun());
            Notify(_target, progress, false);
        }

        /// <summary>Finds a preset of this controller by asset name, ignoring case. Null when there is none.</summary>
        public LightingPreset Find(string presetName)
        {
            if (string.IsNullOrWhiteSpace(presetName))
            {
                return null;
            }

            for (var i = 0; i < _presets.Count; i++)
            {
                var preset = _presets[i];
                if (preset != null && string.Equals(preset.name, presetName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return preset;
                }
            }

            return null;
        }

        /// <summary>Applies a preset at once.</summary>
        public void Apply(LightingPreset preset)
        {
            if (preset == null)
            {
                return;
            }

            _blending = false;
            preset.State.ApplyTo(ResolveSun());
            Finish(preset);
        }

        /// <summary>Blends to a preset over the given seconds. A negative value uses the default duration.</summary>
        public void BlendTo(LightingPreset preset, float seconds)
        {
            if (preset == null)
            {
                return;
            }

            var duration = seconds < 0f ? _defaultBlendSeconds : seconds;
            if (duration <= 0f)
            {
                Apply(preset);
                return;
            }

            _from = LightingState.Capture(ResolveSun());
            _target = preset;
            _elapsed = 0f;
            _duration = duration;
            _blending = true;
        }

        /// <summary>Blends to the preset with this asset name. Returns false when the name is unknown.</summary>
        public bool BlendTo(string presetName, float seconds)
        {
            var preset = Find(presetName);
            if (preset == null)
            {
                return false;
            }

            BlendTo(preset, seconds);
            return true;
        }

        /// <summary>UnityEvent friendly overload: blends to the preset with this name over the default duration.</summary>
        public void BlendToByName(string presetName)
        {
            BlendTo(presetName, -1f);
        }

        /// <summary>The light the presets drive, or null when the scene has no directional light.</summary>
        public Light ResolveSun()
        {
            if (_sun != null)
            {
                return _sun;
            }

            return FindSceneSun();
        }

        /// <summary>The scene's sun (Lighting settings), or the first active directional light, or null.</summary>
        public static Light FindSceneSun()
        {
            var sun = RenderSettings.sun;
            if (sun != null)
            {
                return sun;
            }

            var lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            for (var i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    return lights[i];
                }
            }

            return null;
        }

        /// <summary>Objects the editor records for Undo before applying a preset: the sun and what the listeners change.</summary>
        public void CollectUndoTargets(List<UnityEngine.Object> targets)
        {
            var sun = ResolveSun();
            if (sun != null)
            {
                targets.Add(sun);
                targets.Add(sun.transform);
            }

            _listeners.Clear();
            GetComponents(_listeners);
            for (var i = 0; i < _listeners.Count; i++)
            {
                _listeners[i].CollectUndoTargets(targets);
            }
        }

        private void Finish(LightingPreset preset)
        {
            _blending = false;
            _current = preset;
            if (RenderSettings.ambientMode == AmbientMode.Skybox)
            {
                DynamicGI.UpdateEnvironment();
            }

            preset.State.ApplyTo(ResolveSun());
            Notify(preset, 1f, true);
            PresetChanged?.Invoke(preset);
        }

        private void Notify(LightingPreset preset, float progress, bool final)
        {
            if (_listeners.Count == 0)
            {
                GetComponents(_listeners);
            }

            for (var i = 0; i < _listeners.Count; i++)
            {
                _listeners[i].OnLightingPreset(preset, progress, final);
            }
        }
    }
}
