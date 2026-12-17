using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Studio.Runtime.Localization
{
    /// <summary>
    /// Changes the game's language and remembers the choice. It is a thin layer over the Unity Localization package:
    /// the language itself is <c>LocalizationSettings.SelectedLocale</c>.
    /// </summary>
    public static class LanguageSelector
    {
        /// <summary>The PlayerPrefs key of the default store.</summary>
        public const string PreferenceKey = "Studio.Localization.Language";

        private static ILanguageStore s_store = new PlayerPrefsLanguageStore(PreferenceKey);
        private static bool s_listening;

        /// <summary>Raised with the new language code every time the language changes.</summary>
        public static event Action<string> Changed;

        /// <summary>Where the choice is remembered. Replace it to keep the language somewhere else.</summary>
        public static ILanguageStore Store
        {
            get => s_store;
            set => s_store = value ?? new PlayerPrefsLanguageStore(PreferenceKey);
        }

        /// <summary>True when the project has a Localization settings asset to work with.</summary>
        public static bool IsAvailable => LocalizationSettings.HasSettings;

        /// <summary>The code of the language in use, or an empty string when there is none.</summary>
        public static string Current
        {
            get
            {
                if (!IsAvailable)
                {
                    return string.Empty;
                }

                var locale = LocalizationSettings.SelectedLocale;
                return locale == null ? string.Empty : locale.Identifier.Code;
            }
        }

        /// <summary>The languages of the project, in the order of the Localization settings.</summary>
        public static List<LanguageInfo> GetAvailable()
        {
            var result = new List<LanguageInfo>();
            if (!IsAvailable)
            {
                return result;
            }

            var locales = LocalizationSettings.AvailableLocales.Locales;
            for (var i = 0; i < locales.Count; i++)
            {
                var locale = locales[i];
                if (locale != null)
                {
                    result.Add(new LanguageInfo(locale.Identifier.Code, locale.LocaleName));
                }
            }

            return result;
        }

        /// <summary>Finds the locale of a code ("es" also finds "es-ES"). Null when there is none.</summary>
        public static Locale FindLocale(string code)
        {
            if (!IsAvailable)
            {
                return null;
            }

            var locales = LocalizationSettings.AvailableLocales.Locales;
            var codes = new List<string>(locales.Count);
            for (var i = 0; i < locales.Count; i++)
            {
                codes.Add(locales[i] == null ? string.Empty : locales[i].Identifier.Code);
            }

            var index = LanguageMatcher.FindIndex(codes, code);
            return index < 0 ? null : locales[index];
        }

        /// <summary>Switches to a language and remembers it. Returns false when the project has no such language.</summary>
        public static bool TrySet(string code)
        {
            return Apply(code, true);
        }

        /// <summary>Switches to the next language of the list, wrapping around. Returns the new code.</summary>
        public static string Cycle()
        {
            var available = GetAvailable();
            if (available.Count == 0)
            {
                return string.Empty;
            }

            var codes = new List<string>(available.Count);
            for (var i = 0; i < available.Count; i++)
            {
                codes.Add(available[i].Code);
            }

            var current = LanguageMatcher.FindIndex(codes, Current);
            var next = available[(current + 1) % available.Count].Code;
            TrySet(next);
            return next;
        }

        private static bool Apply(string code, bool remember)
        {
            var locale = FindLocale(code);
            if (locale == null)
            {
                return false;
            }

            LocalizationSettings.SelectedLocale = locale;
            if (remember)
            {
                s_store.Save(locale.Identifier.Code);
            }

            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_listening = false;
            Changed = null;
            s_store = new PlayerPrefsLanguageStore(PreferenceKey);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RestoreSavedLanguage()
        {
            if (!IsAvailable)
            {
                return;
            }

            var operation = LocalizationSettings.InitializationOperation;
            if (operation.IsDone)
            {
                OnLocalizationReady();
            }
            else
            {
                operation.Completed += _ => OnLocalizationReady();
            }
        }

        private static void OnLocalizationReady()
        {
            var saved = s_store.Load();
            if (!string.IsNullOrEmpty(saved))
            {
                Apply(saved, false);
            }

            if (!s_listening)
            {
                s_listening = true;
                LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
            }
        }

        private static void OnSelectedLocaleChanged(Locale locale)
        {
            if (locale == null)
            {
                return;
            }

            var code = locale.Identifier.Code;
            s_store.Save(code);
            Changed?.Invoke(code);
        }
    }
}
