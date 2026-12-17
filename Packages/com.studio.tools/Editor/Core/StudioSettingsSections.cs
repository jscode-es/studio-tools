using System;
using System.Collections.Generic;

namespace Studio.Editor.Core
{
    /// <summary>Finds and orders the sections of the Studio settings page.</summary>
    public static class StudioSettingsSections
    {
        /// <summary>Every section implemented in the loaded editor assemblies, in display order.</summary>
        public static IReadOnlyList<IStudioSettingsSection> Discover()
        {
            var sections = StudioTypeDiscovery.CreateInstances<IStudioSettingsSection>(
                message => StudioLog.Warning("Settings section " + message));
            return Sort(sections);
        }

        /// <summary>Orders by <see cref="IStudioSettingsSection.Order"/>, then title, and drops repeated ids.</summary>
        public static List<IStudioSettingsSection> Sort(IEnumerable<IStudioSettingsSection> sections)
        {
            var unique = new List<IStudioSettingsSection>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var section in sections)
            {
                if (section == null || string.IsNullOrWhiteSpace(section.Id) || !seen.Add(section.Id))
                {
                    continue;
                }

                unique.Add(section);
            }

            unique.Sort((a, b) =>
            {
                var byOrder = a.Order.CompareTo(b.Order);
                return byOrder != 0 ? byOrder : string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase);
            });
            return unique;
        }
    }
}
