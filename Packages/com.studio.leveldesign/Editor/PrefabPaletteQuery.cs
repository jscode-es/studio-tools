using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Search over the prefabs of a palette. Paging reuses <see cref="BlockoutPresetPager"/>.</summary>
    public static class PrefabPaletteQuery
    {
        /// <summary>Items whose prefab name or asset path contain every word of the query, ignoring case. Empty slots are dropped.</summary>
        public static IReadOnlyList<PrefabPalette.Item> Filter(IEnumerable<PrefabPalette.Item> items, string query)
        {
            var words = (query ?? string.Empty).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            return items
                .Where(item => item != null && item.Prefab != null)
                .Where(item =>
                {
                    if (words.Length == 0)
                    {
                        return true;
                    }

                    var text = item.Prefab.name + " " + AssetDatabase.GetAssetPath(item.Prefab);
                    return words.All(word => text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
                })
                .ToList();
        }
    }
}
