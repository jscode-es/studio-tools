using System;
using System.Collections.Generic;
using System.Linq;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Search and paging over the preset list. Pure logic, so it can be tested without a window.</summary>
    public static class BlockoutPresetPager
    {
        public const int DefaultPageSize = 12;

        /// <summary>
        /// Presets whose name, category or shape contain every word of the query, ignoring case. An empty query keeps all.
        /// </summary>
        public static IReadOnlyList<BlockoutPreset> Filter(IReadOnlyList<BlockoutPreset> presets, string query)
        {
            var words = (query ?? string.Empty).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                return presets;
            }

            return presets
                .Where(preset =>
                {
                    var text = $"{preset.Name} {preset.Category} {preset.Shape}";
                    return words.All(word => text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
                })
                .ToList();
        }

        /// <summary>Number of pages for a number of items. Never less than one, so an empty list still has a page.</summary>
        public static int PageCount(int itemCount, int pageSize = DefaultPageSize)
        {
            if (pageSize < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pageSize), pageSize, "A page needs at least one item.");
            }

            return Math.Max(1, (itemCount + pageSize - 1) / pageSize);
        }

        /// <summary>Keeps a page number inside the valid range.</summary>
        public static int ClampPage(int page, int itemCount, int pageSize = DefaultPageSize)
        {
            return Math.Min(Math.Max(page, 0), PageCount(itemCount, pageSize) - 1);
        }

        /// <summary>The items of a page (zero based). A page outside the range is clamped.</summary>
        public static IReadOnlyList<T> Page<T>(IReadOnlyList<T> items, int page, int pageSize = DefaultPageSize)
        {
            var index = ClampPage(page, items.Count, pageSize);
            return items.Skip(index * pageSize).Take(pageSize).ToList();
        }
    }
}
