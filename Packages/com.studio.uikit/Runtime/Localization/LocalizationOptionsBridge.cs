using System.Collections.Generic;
using Studio.Runtime.Localization;
using UnityEngine;

namespace Studio.Runtime.UIKit.Bridges
{
    /// <summary>
    /// Connects the language menu of the options screen to the Localization module: it lists the project's languages,
    /// applies the chosen one and keeps the options in step when the language changes somewhere else.
    /// </summary>
    internal sealed class LocalizationOptionsBridge : IOptionsBridge, IOptionsLanguageSource
    {
        public string CurrentLanguage => LanguageSelector.Current;

        public void Apply(StudioOptionsData data)
        {
            if (!LanguageSelector.IsAvailable || string.IsNullOrEmpty(data.language) || LanguageSelector.Current == data.language)
            {
                return;
            }

            LanguageSelector.TrySet(data.language);
        }

        public IReadOnlyList<LanguageChoice> GetLanguages()
        {
            var result = new List<LanguageChoice>();
            if (!LanguageSelector.IsAvailable)
            {
                return result;
            }

            foreach (var language in LanguageSelector.GetAvailable())
            {
                result.Add(new LanguageChoice(language.Code, language.Name));
            }

            return result;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            var bridge = new LocalizationOptionsBridge();
            StudioOptions.LanguageSource = bridge;
            StudioOptions.AddBridge(bridge);

            LanguageSelector.Changed -= OnLanguageChanged;
            LanguageSelector.Changed += OnLanguageChanged;
        }

        private static void OnLanguageChanged(string code)
        {
            StudioOptions.NotifyLanguage(code);
        }
    }
}
