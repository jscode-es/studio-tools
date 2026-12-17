using System.Collections.Generic;

namespace Studio.Runtime.Interaction
{
    /// <summary>
    /// The keys the player carries (a "Red Key", "Garage Card"...). Names are trimmed and compared exactly.
    /// Empty names are ignored everywhere, so a blank entry in an Inspector list never blocks anything.
    /// </summary>
    public sealed class KeySet
    {
        private readonly HashSet<string> _keys = new HashSet<string>();

        public int Count => _keys.Count;

        public IEnumerable<string> Keys => _keys;

        public static string Normalise(string key)
        {
            return string.IsNullOrWhiteSpace(key) ? string.Empty : key.Trim();
        }

        public bool Add(string key)
        {
            var name = Normalise(key);
            return name.Length > 0 && _keys.Add(name);
        }

        public bool Remove(string key)
        {
            var name = Normalise(key);
            return name.Length > 0 && _keys.Remove(name);
        }

        public bool Has(string key)
        {
            var name = Normalise(key);
            return name.Length > 0 && _keys.Contains(name);
        }

        /// <summary>True when every non-empty required key is held. A null or empty list needs nothing.</summary>
        public bool HasAll(IReadOnlyList<string> required)
        {
            return string.IsNullOrEmpty(FirstMissing(required));
        }

        /// <summary>The first required key the player does not have, or an empty string when none is missing.</summary>
        public string FirstMissing(IReadOnlyList<string> required)
        {
            if (required == null)
            {
                return string.Empty;
            }

            for (var i = 0; i < required.Count; i++)
            {
                var name = Normalise(required[i]);
                if (name.Length > 0 && !_keys.Contains(name))
                {
                    return name;
                }
            }

            return string.Empty;
        }

        public void Clear()
        {
            _keys.Clear();
        }
    }
}
