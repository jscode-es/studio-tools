using System.Text;

namespace Studio.Runtime.Dialogue
{
    /// <summary>
    /// The rules for the ids of dialogues, quests, objectives and nodes: lower case letters, digits, dots, dashes and
    /// underscores, starting with a letter or a digit. Ids are typed in commands and saved in files, so they stay simple.
    /// </summary>
    public static class DialogueIdRules
    {
        public const int MaxLength = 64;

        public static bool IsValid(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > MaxLength)
            {
                return false;
            }

            if (!IsLetterOrDigit(id[0]))
            {
                return false;
            }

            for (var i = 1; i < id.Length; i++)
            {
                var c = id[i];
                if (!IsLetterOrDigit(c) && c != '.' && c != '-' && c != '_')
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Lower case, trimmed, with spaces turned into dashes. It does not make an invalid id valid.</summary>
        public static string Normalise(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(text.Trim().ToLowerInvariant());
            for (var i = 0; i < builder.Length; i++)
            {
                if (builder[i] == ' ')
                {
                    builder[i] = '-';
                }
            }

            return builder.ToString();
        }

        private static bool IsLetterOrDigit(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');
        }
    }
}
