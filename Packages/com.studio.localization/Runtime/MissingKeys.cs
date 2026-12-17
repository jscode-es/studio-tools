using System.Collections.Generic;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace Studio.Runtime.Localization
{
    /// <summary>The keys of one table that have no text in one language.</summary>
    public sealed class MissingKeysResult
    {
        public MissingKeysResult(string tableName, string languageCode, List<string> keys, string error)
        {
            TableName = tableName ?? string.Empty;
            LanguageCode = languageCode ?? string.Empty;
            Keys = keys ?? new List<string>();
            Error = error ?? string.Empty;
        }

        public string TableName { get; }

        public string LanguageCode { get; }

        /// <summary>Keys without an entry, or whose text is empty.</summary>
        public List<string> Keys { get; }

        /// <summary>Why the table could not be checked. Empty when it was checked.</summary>
        public string Error { get; }

        public bool HasError => Error.Length > 0;
    }

    /// <summary>Looks for keys without a translation while the game is running.</summary>
    public static class MissingKeys
    {
        /// <summary>
        /// Checks a string table in a language. It loads the table and waits for it, so use it from tools and
        /// commands, not from gameplay code. Not supported on WebGL.
        /// </summary>
        public static MissingKeysResult Check(TableReference table, string languageCode)
        {
            if (!LanguageSelector.IsAvailable)
            {
                return new MissingKeysResult(string.Empty, languageCode, null, "The project has no Localization settings.");
            }

            var locale = string.IsNullOrWhiteSpace(languageCode) ? LocalizationSettings.SelectedLocale : LanguageSelector.FindLocale(languageCode);
            if (locale == null)
            {
                return new MissingKeysResult(string.Empty, languageCode, null, "There is no language '" + languageCode + "'.");
            }

            var code = locale.Identifier.Code;
            var stringTable = LocalizationSettings.StringDatabase.GetTable(table, locale);
            if (stringTable == null)
            {
                return new MissingKeysResult(string.Empty, code, null, "There is no string table for that name in '" + code + "'.");
            }

            var missing = new List<string>();
            var entries = stringTable.SharedData.Entries;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = stringTable.GetEntry(entries[i].Id);
                if (entry == null || string.IsNullOrWhiteSpace(entry.Value))
                {
                    missing.Add(entries[i].Key);
                }
            }

            return new MissingKeysResult(stringTable.TableCollectionName, code, missing, string.Empty);
        }
    }
}
