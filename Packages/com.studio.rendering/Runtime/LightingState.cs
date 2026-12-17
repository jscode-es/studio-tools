using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Studio.Runtime.LightingRendering
{
    /// <summary>
    /// Everything a lighting preset stores about the look of a scene: skybox, ambient light, fog, reflection intensity
    /// and the main (sun) light. It maps one to one to <see cref="RenderSettings"/> and <see cref="Light"/>, so applying
    /// it needs nothing but native Unity APIs. Values that cannot be blended (the skybox material, the ambient mode,
    /// the fog switch and mode, the shadow type) switch half way through a blend.
    /// </summary>
    [Serializable]
    public sealed class LightingState
    {
        public Material Skybox;

        public AmbientMode AmbientMode = AmbientMode.Skybox;

        public Color AmbientSkyColor = new Color(0.21f, 0.23f, 0.26f, 1f);

        public Color AmbientEquatorColor = new Color(0.11f, 0.12f, 0.13f, 1f);

        public Color AmbientGroundColor = new Color(0.05f, 0.05f, 0.05f, 1f);

        public Color AmbientFlatColor = new Color(0.21f, 0.23f, 0.26f, 1f);

        [Min(0f)]
        public float AmbientIntensity = 1f;

        public bool FogEnabled;

        public FogMode FogMode = FogMode.ExponentialSquared;

        public Color FogColor = new Color(0.5f, 0.5f, 0.5f, 1f);

        [Min(0f)]
        public float FogDensity = 0.01f;

        [Min(0f)]
        public float FogStartDistance;

        [Min(0f)]
        public float FogEndDistance = 300f;

        [Range(0f, 1f)]
        public float ReflectionIntensity = 1f;

        public Color SunColor = Color.white;

        [Min(0f)]
        public float SunIntensity = 1f;

        public Vector3 SunEuler = new Vector3(50f, -30f, 0f);

        public LightShadows SunShadows = LightShadows.Soft;

        [Range(0f, 1f)]
        public float SunShadowStrength = 1f;

        /// <summary>Reads the current scene settings and, when given, the sun light.</summary>
        public static LightingState Capture(Light sun)
        {
            var state = new LightingState
            {
                Skybox = RenderSettings.skybox,
                AmbientMode = RenderSettings.ambientMode,
                AmbientSkyColor = RenderSettings.ambientSkyColor,
                AmbientEquatorColor = RenderSettings.ambientEquatorColor,
                AmbientGroundColor = RenderSettings.ambientGroundColor,
                AmbientFlatColor = RenderSettings.ambientLight,
                AmbientIntensity = RenderSettings.ambientIntensity,
                FogEnabled = RenderSettings.fog,
                FogMode = RenderSettings.fogMode,
                FogColor = RenderSettings.fogColor,
                FogDensity = RenderSettings.fogDensity,
                FogStartDistance = RenderSettings.fogStartDistance,
                FogEndDistance = RenderSettings.fogEndDistance,
                ReflectionIntensity = RenderSettings.reflectionIntensity,
            };

            if (sun != null)
            {
                state.SunColor = sun.color;
                state.SunIntensity = sun.intensity;
                state.SunEuler = sun.transform.eulerAngles;
                state.SunShadows = sun.shadows;
                state.SunShadowStrength = sun.shadowStrength;
            }

            return state;
        }

        /// <summary>A copy that shares the skybox material (a reference) and nothing else.</summary>
        public LightingState Clone()
        {
            return (LightingState)MemberwiseClone();
        }

        /// <summary>
        /// Blends two states. Numbers and colours interpolate, the sun direction follows the shortest rotation, and the
        /// values that cannot blend take <paramref name="from"/> before the middle and <paramref name="to"/> after it.
        /// </summary>
        public static LightingState Lerp(LightingState from, LightingState to, float t)
        {
            t = Mathf.Clamp01(t);
            var late = t >= 0.5f;
            var source = late ? to : from;
            return new LightingState
            {
                Skybox = source.Skybox,
                AmbientMode = source.AmbientMode,
                AmbientSkyColor = Color.Lerp(from.AmbientSkyColor, to.AmbientSkyColor, t),
                AmbientEquatorColor = Color.Lerp(from.AmbientEquatorColor, to.AmbientEquatorColor, t),
                AmbientGroundColor = Color.Lerp(from.AmbientGroundColor, to.AmbientGroundColor, t),
                AmbientFlatColor = Color.Lerp(from.AmbientFlatColor, to.AmbientFlatColor, t),
                AmbientIntensity = Mathf.Lerp(from.AmbientIntensity, to.AmbientIntensity, t),
                FogEnabled = source.FogEnabled,
                FogMode = source.FogMode,
                FogColor = Color.Lerp(from.FogColor, to.FogColor, t),
                FogDensity = Mathf.Lerp(from.FogDensity, to.FogDensity, t),
                FogStartDistance = Mathf.Lerp(from.FogStartDistance, to.FogStartDistance, t),
                FogEndDistance = Mathf.Lerp(from.FogEndDistance, to.FogEndDistance, t),
                ReflectionIntensity = Mathf.Lerp(from.ReflectionIntensity, to.ReflectionIntensity, t),
                SunColor = Color.Lerp(from.SunColor, to.SunColor, t),
                SunIntensity = Mathf.Lerp(from.SunIntensity, to.SunIntensity, t),
                SunEuler = Quaternion.Slerp(Quaternion.Euler(from.SunEuler), Quaternion.Euler(to.SunEuler), t).eulerAngles,
                SunShadows = source.SunShadows,
                SunShadowStrength = Mathf.Lerp(from.SunShadowStrength, to.SunShadowStrength, t),
            };
        }

        /// <summary>Writes the state to the scene settings and, when given, to the sun light.</summary>
        public void ApplyTo(Light sun)
        {
            RenderSettings.skybox = Skybox;
            RenderSettings.ambientMode = AmbientMode;
            RenderSettings.ambientSkyColor = AmbientSkyColor;
            RenderSettings.ambientEquatorColor = AmbientEquatorColor;
            RenderSettings.ambientGroundColor = AmbientGroundColor;
            RenderSettings.ambientLight = AmbientFlatColor;
            RenderSettings.ambientIntensity = AmbientIntensity;
            RenderSettings.fog = FogEnabled;
            RenderSettings.fogMode = FogMode;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogDensity = FogDensity;
            RenderSettings.fogStartDistance = FogStartDistance;
            RenderSettings.fogEndDistance = FogEndDistance;
            RenderSettings.reflectionIntensity = ReflectionIntensity;

            if (sun != null)
            {
                sun.color = SunColor;
                sun.intensity = SunIntensity;
                sun.transform.eulerAngles = SunEuler;
                sun.shadows = SunShadows;
                sun.shadowStrength = SunShadowStrength;
            }
        }
    }
}
