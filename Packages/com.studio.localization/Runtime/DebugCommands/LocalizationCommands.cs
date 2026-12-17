#if UNITY_EDITOR || DEBUG
using System.Text;
using Studio.Runtime.Diagnostics;
using UnityEngine.Scripting;

namespace Studio.Runtime.Localization.DebugCommands
{
    /// <summary>
    /// Localization commands for the Debug Console (only present when the Studio Debug Console package is installed,
    /// and only in the Editor and development builds).
    /// </summary>
    internal static class LocalizationCommands
    {
        private const int MaxListed = 40;

        [Preserve]
        [StudioCommand("lang", Description = "Shows the languages, or switches to one: lang [code].")]
        private static string Lang(string code = "")
        {
            if (!LanguageSelector.IsAvailable)
            {
                return "The project has no Localization settings.";
            }

            if (!string.IsNullOrWhiteSpace(code))
            {
                return LanguageSelector.TrySet(code)
                    ? "Language: " + LanguageSelector.Current + "."
                    : "There is no language '" + code + "'. Use 'lang' to list them.";
            }

            var builder = new StringBuilder("Current: ").Append(LanguageSelector.Current).Append('\n');
            var available = LanguageSelector.GetAvailable();
            for (var i = 0; i < available.Count; i++)
            {
                builder.Append(available[i].Code).Append("  ").Append(available[i].Name).Append('\n');
            }

            return builder.ToString().TrimEnd();
        }

        [Preserve]
        [StudioCommand("missing-keys", Description = "Lists the keys without a translation: missing-keys [table] [language].")]
        private static string MissingKeysCommand(string table = "", string language = "")
        {
            if (!LanguageSelector.IsAvailable)
            {
                return "The project has no Localization settings.";
            }

            var builder = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(table))
            {
                Append(builder, MissingKeys.Check(table, language));
            }
            else
            {
                var tables = LocalizedUiText.GetActiveTables();
                if (tables.Count == 0)
                {
                    return "No table to check. Pass one: missing-keys <table> [language].";
                }

                for (var i = 0; i < tables.Count; i++)
                {
                    Append(builder, MissingKeys.Check(tables[i], language));
                }
            }

            return builder.ToString().TrimEnd();
        }

        private static void Append(StringBuilder builder, MissingKeysResult result)
        {
            if (result.HasError)
            {
                builder.Append(result.Error).Append('\n');
                return;
            }

            if (result.Keys.Count == 0)
            {
                builder.Append(result.TableName).Append(" [").Append(result.LanguageCode).Append("]: nothing is missing.\n");
                return;
            }

            builder.Append(result.TableName).Append(" [").Append(result.LanguageCode).Append("]: ")
                .Append(result.Keys.Count).Append(" missing.\n");
            var shown = result.Keys.Count < MaxListed ? result.Keys.Count : MaxListed;
            for (var i = 0; i < shown; i++)
            {
                builder.Append("  ").Append(result.Keys[i]).Append('\n');
            }

            if (result.Keys.Count > shown)
            {
                builder.Append("  ... and ").Append(result.Keys.Count - shown).Append(" more.\n");
            }
        }
    }
}
#endif
