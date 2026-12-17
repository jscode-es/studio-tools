using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.BuildManager
{
    public enum BuildSizeChange
    {
        Added,
        Removed,
        Grew,
        Shrank,
    }

    /// <summary>How one asset changed between two builds.</summary>
    public sealed class BuildSizeDelta
    {
        public BuildSizeDelta(string path, string type, long beforeBytes, long afterBytes)
        {
            Path = path;
            Type = type;
            BeforeBytes = beforeBytes;
            AfterBytes = afterBytes;
        }

        public string Path { get; }

        public string Type { get; }

        public long BeforeBytes { get; }

        public long AfterBytes { get; }

        public long Delta => AfterBytes - BeforeBytes;

        public BuildSizeChange Change
        {
            get
            {
                if (BeforeBytes == 0)
                {
                    return BuildSizeChange.Added;
                }

                if (AfterBytes == 0)
                {
                    return BuildSizeChange.Removed;
                }

                return Delta > 0 ? BuildSizeChange.Grew : BuildSizeChange.Shrank;
            }
        }
    }

    /// <summary>How one category changed between two builds.</summary>
    public sealed class BuildSizeCategoryDelta
    {
        public BuildSizeCategoryDelta(string category, long beforeBytes, long afterBytes)
        {
            Category = category;
            BeforeBytes = beforeBytes;
            AfterBytes = afterBytes;
        }

        public string Category { get; }

        public long BeforeBytes { get; }

        public long AfterBytes { get; }

        public long Delta => AfterBytes - BeforeBytes;
    }

    /// <summary>What changed between an older build and a newer one.</summary>
    public sealed class BuildSizeComparison
    {
        public BuildSizeComparison(
            BuildSizeReport before,
            BuildSizeReport after,
            IReadOnlyList<BuildSizeDelta> assets,
            IReadOnlyList<BuildSizeCategoryDelta> categories)
        {
            Before = before;
            After = after;
            Assets = assets;
            Categories = categories;
        }

        public BuildSizeReport Before { get; }

        public BuildSizeReport After { get; }

        public IReadOnlyList<BuildSizeDelta> Assets { get; }

        public IReadOnlyList<BuildSizeCategoryDelta> Categories { get; }

        public long TotalDelta => After.totalBytes - Before.totalBytes;

        public double TotalDeltaPercent => Before.totalBytes <= 0 ? 0d : TotalDelta * 100d / Before.totalBytes;

        /// <summary>True when either report left small assets out of its list, so the asset lines are not complete.</summary>
        public bool IsApproximate => Before.IsTruncated || After.IsTruncated;
    }

    /// <summary>Compares two <see cref="BuildSizeReport"/> objects asset by asset and category by category.</summary>
    public static class BuildSizeComparer
    {
        public static BuildSizeComparison Compare(BuildSizeReport before, BuildSizeReport after)
        {
            if (before == null)
            {
                throw new ArgumentNullException(nameof(before));
            }

            if (after == null)
            {
                throw new ArgumentNullException(nameof(after));
            }

            var assets = CompareAssets(before, after);
            var categories = CompareCategories(before, after);
            return new BuildSizeComparison(before, after, assets, categories);
        }

        private static List<BuildSizeDelta> CompareAssets(BuildSizeReport before, BuildSizeReport after)
        {
            var oldSizes = Index(before);
            var newSizes = Index(after);
            var result = new List<BuildSizeDelta>();

            foreach (var pair in newSizes)
            {
                oldSizes.TryGetValue(pair.Key, out var old);
                var delta = new BuildSizeDelta(pair.Value.path, pair.Value.type, old == null ? 0L : old.bytes, pair.Value.bytes);
                if (delta.Delta != 0)
                {
                    result.Add(delta);
                }
            }

            foreach (var pair in oldSizes)
            {
                if (!newSizes.ContainsKey(pair.Key))
                {
                    result.Add(new BuildSizeDelta(pair.Value.path, pair.Value.type, pair.Value.bytes, 0L));
                }
            }

            result.Sort((a, b) =>
            {
                var byMagnitude = Math.Abs(b.Delta).CompareTo(Math.Abs(a.Delta));
                if (byMagnitude != 0)
                {
                    return byMagnitude;
                }

                var byPath = string.CompareOrdinal(a.Path, b.Path);
                return byPath != 0 ? byPath : string.CompareOrdinal(a.Type, b.Type);
            });
            return result;
        }

        private static List<BuildSizeCategoryDelta> CompareCategories(BuildSizeReport before, BuildSizeReport after)
        {
            var oldSizes = SumByCategory(before);
            var newSizes = SumByCategory(after);
            var names = new HashSet<string>(oldSizes.Keys, StringComparer.Ordinal);
            names.UnionWith(newSizes.Keys);

            var result = new List<BuildSizeCategoryDelta>();
            foreach (var name in names)
            {
                oldSizes.TryGetValue(name, out var oldBytes);
                newSizes.TryGetValue(name, out var newBytes);
                if (oldBytes != newBytes)
                {
                    result.Add(new BuildSizeCategoryDelta(name, oldBytes, newBytes));
                }
            }

            result.Sort((a, b) =>
            {
                var byMagnitude = Math.Abs(b.Delta).CompareTo(Math.Abs(a.Delta));
                return byMagnitude != 0 ? byMagnitude : string.CompareOrdinal(a.Category, b.Category);
            });
            return result;
        }

        private static Dictionary<string, BuildSizeAsset> Index(BuildSizeReport report)
        {
            var index = new Dictionary<string, BuildSizeAsset>(StringComparer.Ordinal);
            foreach (var asset in report.assets)
            {
                var key = asset.path + "|" + asset.type;
                if (index.TryGetValue(key, out var existing))
                {
                    existing.bytes += asset.bytes;
                }
                else
                {
                    index[key] = new BuildSizeAsset { path = asset.path, type = asset.type, bytes = asset.bytes };
                }
            }

            return index;
        }

        private static Dictionary<string, long> SumByCategory(BuildSizeReport report)
        {
            var sums = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var asset in report.assets)
            {
                var category = BuildSizeCategories.Of(asset.path, asset.type);
                sums.TryGetValue(category, out var current);
                sums[category] = current + asset.bytes;
            }

            return sums;
        }
    }
}
