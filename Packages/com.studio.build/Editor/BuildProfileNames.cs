using System;
using System.Collections.Generic;
using System.Globalization;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>Naming rules for build profiles.</summary>
    public static class BuildProfileNames
    {
        /// <summary>Returns <paramref name="desired"/>, or the first free "name 2", "name 3"... when it is empty or already used.</summary>
        public static string MakeUnique(string desired, IEnumerable<string> existingNames)
        {
            var baseName = string.IsNullOrWhiteSpace(desired) ? "New profile" : desired.Trim();
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var name in existingNames)
            {
                if (name != null)
                {
                    taken.Add(name.Trim());
                }
            }

            if (!taken.Contains(baseName))
            {
                return baseName;
            }

            for (var suffix = 2; ; suffix++)
            {
                var candidate = baseName + " " + suffix.ToString(CultureInfo.InvariantCulture);
                if (!taken.Contains(candidate))
                {
                    return candidate;
                }
            }
        }
    }
}
