#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Text;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>Splits a typed line into words. Double quotes group words: <c>say "hello world"</c> has two tokens.</summary>
    public static class CommandTokenizer
    {
        /// <summary>Returns false, with a message, when a quote is left open.</summary>
        public static bool TryTokenize(string line, out List<string> tokens, out string error)
        {
            tokens = new List<string>();
            error = null;
            if (string.IsNullOrWhiteSpace(line))
            {
                return true;
            }

            var current = new StringBuilder();
            var inQuotes = false;
            var hasToken = false;

            foreach (var character in line)
            {
                if (character == '"')
                {
                    inQuotes = !inQuotes;
                    hasToken = true;
                    continue;
                }

                if (!inQuotes && char.IsWhiteSpace(character))
                {
                    if (hasToken)
                    {
                        tokens.Add(current.ToString());
                        current.Length = 0;
                        hasToken = false;
                    }

                    continue;
                }

                current.Append(character);
                hasToken = true;
            }

            if (inQuotes)
            {
                tokens = new List<string>();
                error = "A quote was opened but never closed.";
                return false;
            }

            if (hasToken)
            {
                tokens.Add(current.ToString());
            }

            return true;
        }
    }
}
#endif
