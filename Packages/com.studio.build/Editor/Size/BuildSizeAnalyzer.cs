using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>One line of a grouped view of a report: a category or a folder with its size.</summary>
    public sealed class BuildSizeGroup
    {
        public BuildSizeGroup(string name, long bytes, int count)
        {
            Name = name;
            Bytes = bytes;
            Count = count;
        }

        public string Name { get; }

        public long Bytes { get; }

        public int Count { get; }
    }

    /// <summary>Turns the raw sizes Unity reports into a <see cref="BuildSizeReport"/> and answers questions about it.</summary>
    public static class BuildSizeAnalyzer
    {
        public const int DefaultMaxAssets = 2000;
        public const string GeneratedPath = "(generated)";

        /// <summary>
        /// Merges entries with the same path and type, sorts them from largest to smallest and keeps at most
        /// <paramref name="maxAssets"/> of them. The rest is summed, so the totals stay exact.
        /// </summary>
        public static BuildSizeReport Create(
            IEnumerable<BuildSizeAsset> rawAssets,
            IEnumerable<BuildSizeFile> rawFiles,
            long totalBytes,
            int maxAssets = DefaultMaxAssets)
        {
            var merged = new Dictionary<string, BuildSizeAsset>(StringComparer.Ordinal);
            long assetBytes = 0;

            if (rawAssets != null)
            {
                foreach (var raw in rawAssets)
                {
                    if (raw == null)
                    {
                        continue;
                    }

                    var path = string.IsNullOrEmpty(raw.path) ? GeneratedPath : raw.path.Replace('\\', '/');
                    var type = BuildSizeCategories.ShortTypeName(raw.type);
                    var bytes = Math.Max(0L, raw.bytes);
                    assetBytes += bytes;

                    var key = path + "|" + type;
                    if (merged.TryGetValue(key, out var existing))
                    {
                        existing.bytes += bytes;
                    }
                    else
                    {
                        merged[key] = new BuildSizeAsset { path = path, type = type, bytes = bytes };
                    }
                }
            }

            var sorted = new List<BuildSizeAsset>(merged.Values);
            sorted.Sort(CompareLargestFirst);

            var report = new BuildSizeReport
            {
                totalBytes = Math.Max(totalBytes, assetBytes),
                assetBytes = assetBytes,
            };

            var cap = maxAssets > 0 ? maxAssets : DefaultMaxAssets;
            for (var i = 0; i < sorted.Count; i++)
            {
                if (i < cap)
                {
                    report.assets.Add(sorted[i]);
                }
                else
                {
                    report.omittedCount++;
                    report.omittedBytes += sorted[i].bytes;
                }
            }

            if (rawFiles != null)
            {
                foreach (var file in rawFiles)
                {
                    if (file != null)
                    {
                        report.files.Add(new BuildSizeFile { path = file.path, role = file.role, bytes = Math.Max(0L, file.bytes) });
                    }
                }

                report.files.Sort((a, b) => b.bytes != a.bytes ? b.bytes.CompareTo(a.bytes) : string.CompareOrdinal(a.path, b.path));
            }

            return report;
        }

        /// <summary>Sizes per category, largest first. Assets that were left out of the list are shown as one line.</summary>
        public static List<BuildSizeGroup> ByCategory(BuildSizeReport report)
        {
            var bytes = new Dictionary<string, long>(StringComparer.Ordinal);
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);

            foreach (var asset in report.assets)
            {
                var category = BuildSizeCategories.Of(asset.path, asset.type);
                bytes.TryGetValue(category, out var current);
                counts.TryGetValue(category, out var count);
                bytes[category] = current + asset.bytes;
                counts[category] = count + 1;
            }

            return ToGroups(bytes, counts, report);
        }

        /// <summary>Sizes per folder, taking the first <paramref name="depth"/> folders of each path.</summary>
        public static List<BuildSizeGroup> ByFolder(BuildSizeReport report, int depth)
        {
            var bytes = new Dictionary<string, long>(StringComparer.Ordinal);
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);

            foreach (var asset in report.assets)
            {
                var folder = FolderOf(asset.path, depth);
                bytes.TryGetValue(folder, out var current);
                counts.TryGetValue(folder, out var count);
                bytes[folder] = current + asset.bytes;
                counts[folder] = count + 1;
            }

            return ToGroups(bytes, counts, report);
        }

        /// <summary>"Assets/Art/Hero/body.png" at depth 2 is "Assets/Art".</summary>
        public static string FolderOf(string path, int depth)
        {
            if (string.IsNullOrEmpty(path) || path == GeneratedPath)
            {
                return GeneratedPath;
            }

            var segments = path.Replace('\\', '/').Split('/');
            if (segments.Length <= 1)
            {
                return "(root)";
            }

            var take = Math.Max(1, Math.Min(depth, segments.Length - 1));
            return string.Join("/", segments, 0, take);
        }

        /// <summary>The assets whose path, type or category contains every word of the filter, largest first.</summary>
        public static List<BuildSizeAsset> Filter(BuildSizeReport report, string filter)
        {
            var result = new List<BuildSizeAsset>();
            var words = SplitWords(filter);
            foreach (var asset in report.assets)
            {
                if (Matches(words, asset.path, asset.type, BuildSizeCategories.Of(asset.path, asset.type)))
                {
                    result.Add(asset);
                }
            }

            return result;
        }

        internal static string[] SplitWords(string filter)
        {
            return string.IsNullOrWhiteSpace(filter)
                ? Array.Empty<string>()
                : filter.Trim().ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        }

        internal static bool Matches(string[] words, params string[] haystacks)
        {
            if (words.Length == 0)
            {
                return true;
            }

            foreach (var word in words)
            {
                var found = false;
                foreach (var text in haystacks)
                {
                    if (!string.IsNullOrEmpty(text) && text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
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

        private static List<BuildSizeGroup> ToGroups(Dictionary<string, long> bytes, Dictionary<string, int> counts, BuildSizeReport report)
        {
            var groups = new List<BuildSizeGroup>();
            foreach (var pair in bytes)
            {
                groups.Add(new BuildSizeGroup(pair.Key, pair.Value, counts[pair.Key]));
            }

            if (report.omittedCount > 0)
            {
                groups.Add(new BuildSizeGroup("(smaller assets left out of the list)", report.omittedBytes, report.omittedCount));
            }

            groups.Sort((a, b) => b.Bytes != a.Bytes ? b.Bytes.CompareTo(a.Bytes) : string.CompareOrdinal(a.Name, b.Name));
            return groups;
        }

        private static int CompareLargestFirst(BuildSizeAsset a, BuildSizeAsset b)
        {
            if (a.bytes != b.bytes)
            {
                return b.bytes.CompareTo(a.bytes);
            }

            var byPath = string.CompareOrdinal(a.path, b.path);
            return byPath != 0 ? byPath : string.CompareOrdinal(a.type, b.type);
        }
    }
}
