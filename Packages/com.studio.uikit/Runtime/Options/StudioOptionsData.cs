using System;
using UnityEngine;

namespace Studio.Runtime.UIKit
{
    /// <summary>
    /// What the player chose in the options menu: audio, display, language and controls. It is a plain serializable
    /// class so it can be saved as JSON, tested without Unity objects and read by any game system.
    /// </summary>
    [Serializable]
    public sealed class StudioOptionsData
    {
        public const int CurrentVersion = 1;
        public const float MinSensitivity = 0.1f;
        public const float MaxSensitivity = 5f;

        public int version = CurrentVersion;

        public float masterVolume = 1f;
        public float musicVolume = 0.8f;
        public float sfxVolume = 1f;

        public bool fullscreen = true;

        /// <summary>The chosen resolution. Zero in both means "keep the current one".</summary>
        public int width;

        public int height;

        /// <summary>The index of the quality level, or -1 to keep the project's current one.</summary>
        public int qualityLevel = -1;

        public bool vsync = true;

        /// <summary>The language code (for example "es"). Empty means "leave it to the language system".</summary>
        public string language = string.Empty;

        public bool subtitles = true;

        /// <summary>A multiplier for the look speed, 1 being the game's own default.</summary>
        public float sensitivity = 1f;

        public bool invertY;

        public static StudioOptionsData Defaults()
        {
            return new StudioOptionsData();
        }

        public StudioOptionsData Clone()
        {
            return (StudioOptionsData)MemberwiseClone();
        }

        /// <summary>Puts every value back into its valid range. Bad numbers (NaN, infinity) fall back to the defaults.</summary>
        public void Sanitize()
        {
            version = CurrentVersion;
            masterVolume = Safe(masterVolume, 1f, 0f, 1f);
            musicVolume = Safe(musicVolume, 0.8f, 0f, 1f);
            sfxVolume = Safe(sfxVolume, 1f, 0f, 1f);
            sensitivity = Safe(sensitivity, 1f, MinSensitivity, MaxSensitivity);

            if (width <= 0 || height <= 0)
            {
                width = 0;
                height = 0;
            }

            if (qualityLevel < -1)
            {
                qualityLevel = -1;
            }

            language = language ?? string.Empty;
        }

        public string ToJson()
        {
            return JsonUtility.ToJson(this);
        }

        /// <summary>Reads saved options. An empty or damaged text gives the defaults instead of an error.</summary>
        public static StudioOptionsData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return Defaults();
            }

            try
            {
                // Overwrite keeps the default of every value the saved text does not have (an older version).
                var data = Defaults();
                JsonUtility.FromJsonOverwrite(json, data);
                data.Sanitize();
                return data;
            }
            catch (ArgumentException)
            {
                return Defaults();
            }
        }

        private static float Safe(float value, float fallback, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return fallback;
            }

            return Mathf.Clamp(value, min, max);
        }
    }
}
