using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.UIKit
{
    /// <summary>
    /// The player's options (audio, display, language, controls) in one place. The options menu edits them through
    /// <see cref="Update"/>; they are saved on their own and applied again every time the game starts. Other systems read
    /// <see cref="Data"/> (for example the subtitles or the look sensitivity) and listen to <see cref="Changed"/>.
    /// </summary>
    public static class StudioOptions
    {
        /// <summary>The PlayerPrefs key of the default store.</summary>
        public const string PreferenceKey = "Studio.UIKit.Options";

        private static readonly List<IOptionsBridge> s_bridges = new List<IOptionsBridge>();
        private static readonly IOptionsBridge s_unityBridge = new UnityOptionsBridge();

        private static IOptionsStore s_store = new PlayerPrefsOptionsStore(PreferenceKey);
        private static StudioOptionsData s_data;
        private static bool s_dirty;

        /// <summary>Raised after the options changed and were applied.</summary>
        public static event Action<StudioOptionsData> Changed;

        /// <summary>When false only the bridges are applied, not Unity's own display settings. Tests use it.</summary>
        public static bool ApplyToUnity { get; set; } = true;

        /// <summary>Provides the languages of the language menu. Null when there is no language system.</summary>
        public static IOptionsLanguageSource LanguageSource { get; set; }

        /// <summary>Where the options are kept.</summary>
        public static IOptionsStore Store
        {
            get => s_store;
            set
            {
                s_store = value ?? new PlayerPrefsOptionsStore(PreferenceKey);
                s_data = null;
            }
        }

        /// <summary>True when the player has changed an option before.</summary>
        public static bool HasSavedOptions => s_store.Exists;

        /// <summary>The current options. Read it freely; change it through <see cref="Update"/>.</summary>
        public static StudioOptionsData Data
        {
            get
            {
                EnsureLoaded();
                return s_data;
            }
        }

        /// <summary>Adds a part of the game that reacts to the options. It receives the current options right away.</summary>
        public static void AddBridge(IOptionsBridge bridge)
        {
            if (bridge == null || s_bridges.Contains(bridge))
            {
                return;
            }

            s_bridges.Add(bridge);
            if (HasSavedOptions)
            {
                ApplyTo(bridge);
            }
        }

        public static void RemoveBridge(IOptionsBridge bridge)
        {
            s_bridges.Remove(bridge);
        }

        /// <summary>Changes the options, keeps them valid, applies them, stores them and tells the listeners.</summary>
        public static void Update(Action<StudioOptionsData> edit)
        {
            if (edit == null)
            {
                return;
            }

            EnsureLoaded();
            edit(s_data);
            s_data.Sanitize();
            Persist();
            ApplyAll();
            Changed?.Invoke(s_data);
        }

        /// <summary>Applies the current options again, for example after a scene change that reset a system.</summary>
        public static void Apply()
        {
            EnsureLoaded();
            ApplyAll();
        }

        public static void ResetToDefaults()
        {
            Update(data =>
            {
                var defaults = StudioOptionsData.Defaults();
                data.masterVolume = defaults.masterVolume;
                data.musicVolume = defaults.musicVolume;
                data.sfxVolume = defaults.sfxVolume;
                data.fullscreen = defaults.fullscreen;
                data.width = defaults.width;
                data.height = defaults.height;
                data.qualityLevel = defaults.qualityLevel;
                data.vsync = defaults.vsync;
                data.language = defaults.language;
                data.subtitles = defaults.subtitles;
                data.sensitivity = defaults.sensitivity;
                data.invertY = defaults.invertY;
            });
        }

        /// <summary>Records a language that changed somewhere else (the language system) without applying it again.</summary>
        public static void NotifyLanguage(string code)
        {
            EnsureLoaded();
            var value = code ?? string.Empty;
            if (s_data.language == value)
            {
                return;
            }

            s_data.language = value;
            Persist();
            Changed?.Invoke(s_data);
        }

        /// <summary>Writes the options to the disk. The menu calls it when it closes and the game when it quits.</summary>
        public static void Flush()
        {
            if (!s_dirty)
            {
                return;
            }

            s_dirty = false;
            s_store.Flush();
        }

        /// <summary>Forgets everything held in memory. For tests and for entering Play Mode without a domain reload.</summary>
        public static void ResetState()
        {
            s_bridges.Clear();
            s_data = null;
            s_dirty = false;
            s_store = new PlayerPrefsOptionsStore(PreferenceKey);
            Changed = null;
            LanguageSource = null;
            ApplyToUnity = true;
        }

        private static void EnsureLoaded()
        {
            if (s_data == null)
            {
                s_data = StudioOptionsData.FromJson(s_store.Read());
            }
        }

        private static void Persist()
        {
            s_store.Write(s_data.ToJson());
            s_dirty = true;
        }

        private static void ApplyAll()
        {
            if (ApplyToUnity)
            {
                ApplyTo(s_unityBridge);
            }

            for (var i = 0; i < s_bridges.Count; i++)
            {
                ApplyTo(s_bridges[i]);
            }
        }

        private static void ApplyTo(IOptionsBridge bridge)
        {
            EnsureLoaded();
            try
            {
                bridge.Apply(s_data);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Studio] An options bridge failed: " + exception.Message);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            ResetState();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplySavedOnStart()
        {
            Application.quitting -= Flush;
            Application.quitting += Flush;

            if (HasSavedOptions)
            {
                Apply();
            }
        }
    }
}
