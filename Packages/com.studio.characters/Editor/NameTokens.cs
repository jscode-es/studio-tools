using System.Collections.Generic;
using System.Text;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>Splits a name into words: "WalkForward_02" and "walk forward 02" both give walk, forward, 02.</summary>
    public static class NameTokens
    {
        public static List<string> Split(string text)
        {
            var tokens = new List<string>();
            if (string.IsNullOrEmpty(text))
            {
                return tokens;
            }

            var current = new StringBuilder();
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (!char.IsLetterOrDigit(c))
                {
                    Flush(tokens, current);
                    continue;
                }

                if (current.Length > 0 && IsBoundary(text, i))
                {
                    Flush(tokens, current);
                }

                current.Append(c);
            }

            Flush(tokens, current);
            return tokens;
        }

        private static bool IsBoundary(string text, int index)
        {
            var previous = text[index - 1];
            var c = text[index];

            // walkForward: a lower case letter followed by an upper case one.
            if (char.IsLower(previous) && char.IsUpper(c))
            {
                return true;
            }

            // Idle01 or 01Idle: letters and digits are different words.
            if (char.IsLetter(previous) != char.IsLetter(c))
            {
                return true;
            }

            // XMLFile: the last capital of an acronym starts the next word.
            return char.IsUpper(previous) && char.IsUpper(c) && index + 1 < text.Length && char.IsLower(text[index + 1]);
        }

        private static void Flush(List<string> tokens, StringBuilder current)
        {
            if (current.Length == 0)
            {
                return;
            }

            tokens.Add(current.ToString());
            current.Length = 0;
        }
    }
}
