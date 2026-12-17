using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.Localization
{
    /// <summary>Why a text needs attention.</summary>
    public enum TranslationProblemKind
    {
        /// <summary>The language has no entry for the key.</summary>
        Missing,

        /// <summary>The entry exists but its text is empty.</summary>
        Empty
    }

    /// <summary>One text that is missing or empty.</summary>
    public readonly struct TranslationProblem
    {
        public TranslationProblem(string table, string key, string language, TranslationProblemKind kind)
        {
            Table = table;
            Key = key;
            Language = language;
            Kind = kind;
        }

        public string Table { get; }

        public string Key { get; }

        public string Language { get; }

        public TranslationProblemKind Kind { get; }
    }

    /// <summary>How complete one language is across every table.</summary>
    public sealed class LanguageStatus
    {
        public LanguageStatus(string code)
        {
            Code = code;
        }

        public string Code { get; }

        /// <summary>The keys the language should have: all the keys of the tables that include it.</summary>
        public int Total { get; internal set; }

        /// <summary>Keys with a text.</summary>
        public int Translated { get; internal set; }

        /// <summary>Keys the language has no entry for.</summary>
        public int Missing { get; internal set; }

        /// <summary>Keys with an entry whose text is empty.</summary>
        public int Empty { get; internal set; }

        /// <summary>The share of keys that have a text, from 0 to 100. A language with no keys counts as complete.</summary>
        public float Percent => Total == 0 ? 100f : Translated * 100f / Total;

        public bool IsComplete => Missing == 0 && Empty == 0;
    }

    /// <summary>Works out how complete each language is.</summary>
    public static class TranslationAnalyzer
    {
        /// <summary>The status of every language that appears in any table, in order of first appearance.</summary>
        public static List<LanguageStatus> GetStatus(IEnumerable<TranslationSet> tables)
        {
            var result = new List<LanguageStatus>();
            var byCode = new Dictionary<string, LanguageStatus>(StringComparer.OrdinalIgnoreCase);
            if (tables == null)
            {
                return result;
            }

            foreach (var table in tables)
            {
                for (var l = 0; l < table.Languages.Count; l++)
                {
                    var code = table.Languages[l];
                    if (!byCode.TryGetValue(code, out var status))
                    {
                        status = new LanguageStatus(code);
                        byCode[code] = status;
                        result.Add(status);
                    }

                    for (var k = 0; k < table.Keys.Count; k++)
                    {
                        status.Total++;
                        var text = table.Get(code, table.Keys[k]);
                        if (text == null)
                        {
                            status.Missing++;
                        }
                        else if (string.IsNullOrWhiteSpace(text))
                        {
                            status.Empty++;
                        }
                        else
                        {
                            status.Translated++;
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>Every missing or empty text of the tables, optionally for one language only.</summary>
        public static List<TranslationProblem> FindProblems(IEnumerable<TranslationSet> tables, string onlyLanguage = null)
        {
            var result = new List<TranslationProblem>();
            if (tables == null)
            {
                return result;
            }

            foreach (var table in tables)
            {
                for (var l = 0; l < table.Languages.Count; l++)
                {
                    var code = table.Languages[l];
                    if (!string.IsNullOrEmpty(onlyLanguage) && !string.Equals(code, onlyLanguage, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    for (var k = 0; k < table.Keys.Count; k++)
                    {
                        var text = table.Get(code, table.Keys[k]);
                        if (text == null)
                        {
                            result.Add(new TranslationProblem(table.TableName, table.Keys[k], code, TranslationProblemKind.Missing));
                        }
                        else if (string.IsNullOrWhiteSpace(text))
                        {
                            result.Add(new TranslationProblem(table.TableName, table.Keys[k], code, TranslationProblemKind.Empty));
                        }
                    }
                }
            }

            return result;
        }
    }
}
