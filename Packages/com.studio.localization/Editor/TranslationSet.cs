using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.Localization
{
    /// <summary>
    /// The texts of one string table in every language, as plain data. The editor reads the Unity Localization
    /// tables into this class, so the rules (status, CSV, unused keys) work without Unity objects and can be tested.
    /// </summary>
    public sealed class TranslationSet
    {
        private readonly List<string> _keys = new List<string>();
        private readonly HashSet<string> _keySet = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> _languages = new List<string>();
        private readonly Dictionary<string, Dictionary<string, string>> _texts = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public TranslationSet(string tableName)
        {
            TableName = tableName ?? string.Empty;
        }

        public string TableName { get; }

        /// <summary>The keys, in table order.</summary>
        public IReadOnlyList<string> Keys => _keys;

        /// <summary>The language codes of the table.</summary>
        public IReadOnlyList<string> Languages => _languages;

        public bool ContainsKey(string key) => key != null && _keySet.Contains(key);

        public void AddKey(string key)
        {
            if (string.IsNullOrEmpty(key) || !_keySet.Add(key))
            {
                return;
            }

            _keys.Add(key);
        }

        /// <summary>Adds a language with no texts yet. Does nothing if it already exists.</summary>
        public void AddLanguage(string code)
        {
            if (string.IsNullOrWhiteSpace(code) || _texts.ContainsKey(code))
            {
                return;
            }

            _languages.Add(code);
            _texts[code] = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        public bool HasLanguage(string code) => code != null && _texts.ContainsKey(code);

        /// <summary>Sets the text of a key in a language. The key and the language are created when needed.</summary>
        public void Set(string language, string key, string text)
        {
            AddKey(key);
            AddLanguage(language);
            if (_texts.TryGetValue(language, out var map) && key != null)
            {
                map[key] = text ?? string.Empty;
            }
        }

        /// <summary>The text of a key in a language, or null when that language has no entry for the key.</summary>
        public string Get(string language, string key)
        {
            if (language == null || key == null || !_texts.TryGetValue(language, out var map))
            {
                return null;
            }

            return map.TryGetValue(key, out var text) ? text : null;
        }
    }
}
