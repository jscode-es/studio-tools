using UnityEngine;

namespace Studio.Runtime.UIKit
{
    /// <summary>Where the options are kept. Replace it to save somewhere else (a cloud profile, a file).</summary>
    public interface IOptionsStore
    {
        bool Exists { get; }

        string Read();

        /// <summary>Stores the text in memory. It reaches the disk on <see cref="Flush"/>.</summary>
        void Write(string json);

        void Flush();
    }

    /// <summary>Keeps the options in PlayerPrefs.</summary>
    public sealed class PlayerPrefsOptionsStore : IOptionsStore
    {
        private readonly string _key;

        public PlayerPrefsOptionsStore(string key)
        {
            _key = key;
        }

        public bool Exists => PlayerPrefs.HasKey(_key);

        public string Read()
        {
            return PlayerPrefs.GetString(_key, string.Empty);
        }

        public void Write(string json)
        {
            PlayerPrefs.SetString(_key, json ?? string.Empty);
        }

        public void Flush()
        {
            PlayerPrefs.Save();
        }
    }

    /// <summary>Applies the options to one part of the game (audio, language...). Packages add their own through <see cref="StudioOptions.AddBridge"/>.</summary>
    public interface IOptionsBridge
    {
        void Apply(StudioOptionsData data);
    }

    /// <summary>A language the player can choose.</summary>
    public readonly struct LanguageChoice
    {
        public LanguageChoice(string code, string name)
        {
            Code = code ?? string.Empty;
            Name = string.IsNullOrEmpty(name) ? Code : name;
        }

        public string Code { get; }

        public string Name { get; }
    }

    /// <summary>Tells the options menu which languages exist. The Localization bridge provides it.</summary>
    public interface IOptionsLanguageSource
    {
        System.Collections.Generic.IReadOnlyList<LanguageChoice> GetLanguages();

        string CurrentLanguage { get; }
    }
}
