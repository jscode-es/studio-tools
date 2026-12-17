using System;
using System.Collections.Generic;

namespace Studio.Runtime.Localization
{
    /// <summary>
    /// Finds the language a code refers to among the available ones. Plain C#, so it can be tested without the
    /// Localization package.
    /// </summary>
    public static class LanguageMatcher
    {
        /// <summary>
        /// Returns the index of the best match in <paramref name="available"/>, or -1. An exact code wins (case and
        /// "_" versus "-" are ignored); otherwise the first code with the same language part ("es" matches "es-ES").
        /// </summary>
        public static int FindIndex(IReadOnlyList<string> available, string wanted)
        {
            if (available == null || string.IsNullOrWhiteSpace(wanted))
            {
                return -1;
            }

            var target = Normalise(wanted);
            for (var i = 0; i < available.Count; i++)
            {
                if (string.Equals(Normalise(available[i]), target, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            var language = LanguagePart(target);
            for (var i = 0; i < available.Count; i++)
            {
                if (string.Equals(LanguagePart(Normalise(available[i])), language, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        private static string Normalise(string code)
        {
            return code.Trim().Replace('_', '-');
        }

        private static string LanguagePart(string code)
        {
            var dash = code.IndexOf('-');
            return dash < 0 ? code : code.Substring(0, dash);
        }
    }
}
