using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.Localization
{
    /// <summary>One text that an import would write.</summary>
    public readonly struct CsvChange
    {
        public CsvChange(string key, string language, string oldText, string newText, bool isNewKey)
        {
            Key = key;
            Language = language;
            OldText = oldText;
            NewText = newText;
            IsNewKey = isNewKey;
        }

        public string Key { get; }

        public string Language { get; }

        /// <summary>The current text, or null when the language has no entry for the key.</summary>
        public string OldText { get; }

        public string NewText { get; }

        /// <summary>True when the key is not in the table yet.</summary>
        public bool IsNewKey { get; }
    }

    /// <summary>What importing a CSV would do, worked out before anything is written.</summary>
    public sealed class CsvImportPlan
    {
        public List<CsvChange> Changes { get; } = new List<CsvChange>();

        /// <summary>Columns of languages the table does not have. They are ignored.</summary>
        public List<string> UnknownLanguages { get; } = new List<string>();

        /// <summary>Things the importer skipped, written for the person who reads the report.</summary>
        public List<string> Problems { get; } = new List<string>();

        /// <summary>Set when the file cannot be imported at all.</summary>
        public string Error { get; internal set; } = string.Empty;

        public int NewKeys { get; internal set; }

        /// <summary>Texts that already had the value in the file.</summary>
        public int Unchanged { get; internal set; }

        public bool HasError => Error.Length > 0;

        public bool HasChanges => Changes.Count > 0;

        /// <summary>Writes the changes into a <see cref="TranslationSet"/>.</summary>
        public void ApplyTo(TranslationSet set)
        {
            for (var i = 0; i < Changes.Count; i++)
            {
                set.Set(Changes[i].Language, Changes[i].Key, Changes[i].NewText);
            }
        }
    }

    /// <summary>
    /// The CSV format that translators receive: one file per table, a first column <c>Key</c> and one column per
    /// language code.
    /// </summary>
    public static class TranslationCsv
    {
        public const string KeyColumn = "Key";

        public static string Export(TranslationSet set, char delimiter)
        {
            var rows = new List<IReadOnlyList<string>>();
            var header = new List<string> { KeyColumn };
            header.AddRange(set.Languages);
            rows.Add(header);

            for (var k = 0; k < set.Keys.Count; k++)
            {
                var row = new List<string>(header.Count) { set.Keys[k] };
                for (var l = 0; l < set.Languages.Count; l++)
                {
                    row.Add(set.Get(set.Languages[l], set.Keys[k]) ?? string.Empty);
                }

                rows.Add(row);
            }

            return CsvCodec.Write(rows, delimiter);
        }

        /// <summary>
        /// Compares a CSV with the table. Empty cells are ignored (they never erase a text), columns of unknown
        /// languages are skipped, and unknown keys are skipped unless <paramref name="addNewKeys"/> is set.
        /// </summary>
        public static CsvImportPlan Plan(TranslationSet current, string csvText, bool addNewKeys)
        {
            var plan = new CsvImportPlan();
            var rows = CsvCodec.Parse(csvText, CsvCodec.DetectDelimiter(csvText));
            if (rows.Count == 0)
            {
                plan.Error = "The file is empty.";
                return plan;
            }

            var header = rows[0];
            if (header.Count == 0 || !string.Equals(header[0].Trim(), KeyColumn, StringComparison.OrdinalIgnoreCase))
            {
                plan.Error = "The first column must be named '" + KeyColumn + "'.";
                return plan;
            }

            var columns = new string[header.Count];
            for (var c = 1; c < header.Count; c++)
            {
                var code = header[c].Trim();
                if (code.Length == 0)
                {
                    continue;
                }

                if (current.HasLanguage(code))
                {
                    columns[c] = FindCode(current, code);
                }
                else
                {
                    plan.UnknownLanguages.Add(code);
                }
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var r = 1; r < rows.Count; r++)
            {
                var row = rows[r];
                var key = row.Count > 0 ? row[0].Trim() : string.Empty;
                if (key.Length == 0)
                {
                    plan.Problems.Add("Line " + (r + 1) + " has no key.");
                    continue;
                }

                if (!seen.Add(key))
                {
                    plan.Problems.Add("The key '" + key + "' appears more than once. Only the first row is used.");
                    continue;
                }

                var exists = current.ContainsKey(key);
                if (!exists && !addNewKeys)
                {
                    plan.Problems.Add("The key '" + key + "' is not in the table.");
                    continue;
                }

                var countedNew = false;
                for (var c = 1; c < header.Count && c < row.Count; c++)
                {
                    if (columns[c] == null || row[c].Length == 0)
                    {
                        continue;
                    }

                    var old = exists ? current.Get(columns[c], key) : null;
                    if (old == row[c])
                    {
                        plan.Unchanged++;
                        continue;
                    }

                    plan.Changes.Add(new CsvChange(key, columns[c], old, row[c], !exists));
                    if (!exists && !countedNew)
                    {
                        plan.NewKeys++;
                        countedNew = true;
                    }
                }
            }

            return plan;
        }

        private static string FindCode(TranslationSet set, string code)
        {
            for (var i = 0; i < set.Languages.Count; i++)
            {
                if (string.Equals(set.Languages[i], code, StringComparison.OrdinalIgnoreCase))
                {
                    return set.Languages[i];
                }
            }

            return code;
        }
    }
}
