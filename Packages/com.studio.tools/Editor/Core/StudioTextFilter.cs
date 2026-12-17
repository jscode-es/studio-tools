using System;
using System.Collections.Generic;

namespace Studio.Editor.Core
{
    /// <summary>
    /// The rule behind every search box of Studio: the words of the query must all appear, in any order, in the
    /// texts of the item. Letter case is ignored. An empty query matches everything.
    /// </summary>
    public static class StudioTextFilter
    {
        public static bool Matches(string query, IEnumerable<string> texts)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return true;
            }

            var words = query.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                return true;
            }

            var haystack = new List<string>();
            if (texts != null)
            {
                foreach (var text in texts)
                {
                    if (!string.IsNullOrEmpty(text))
                    {
                        haystack.Add(text);
                    }
                }
            }

            foreach (var word in words)
            {
                var found = false;
                foreach (var text in haystack)
                {
                    if (text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    return false;
                }
            }

            return true;
        }

        public static bool Matches(string query, params string[] texts)
        {
            return Matches(query, (IEnumerable<string>)texts);
        }
    }
}
