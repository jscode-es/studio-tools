using UnityEngine;

namespace Studio.Runtime.Localization
{
    /// <summary>Where the chosen language is remembered between sessions.</summary>
    public interface ILanguageStore
    {
        /// <summary>The saved language code, or an empty string when none was saved.</summary>
        string Load();

        void Save(string code);
    }

    /// <summary>Remembers the language in PlayerPrefs. It is the default store.</summary>
    public sealed class PlayerPrefsLanguageStore : ILanguageStore
    {
        private readonly string _key;

        public PlayerPrefsLanguageStore(string key)
        {
            _key = key;
        }

        public string Load() => PlayerPrefs.GetString(_key, string.Empty);

        public void Save(string code)
        {
            PlayerPrefs.SetString(_key, code ?? string.Empty);
            PlayerPrefs.Save();
        }
    }
}
