using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.Localization
{
    /// <summary>The key search of the window.</summary>
    public static class KeyFilter
    {
        /// <summary>
        /// True when every word of the query appears, ignoring case, in the key or in one of the texts. An empty
        /// query matches everything.
        /// </summary>
        public static bool Matches(string query, string key, IEnumerable<string> texts)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return true;
            }

            var words = query.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var word in words)
            {
                if (Contains(key, word))
                {
                    continue;
                }

                var found = false;
                if (texts != null)
                {
                    foreach (var text in texts)
                    {
                        if (Contains(text, word))
                        {
                            found = true;
                            break;
                        }
                    }
                }

                if (!found)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool Contains(string text, string word)
        {
            return text != null && text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
