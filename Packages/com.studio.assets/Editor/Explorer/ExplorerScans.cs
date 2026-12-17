using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

namespace Studio.Editor.Modules.ProjectExplorer
{
    /// <summary>
    /// Reads the references of every asset a few at a time, so the editor stays usable while a large project is scanned.
    /// Call <see cref="Step"/> from the editor update until it returns true.
    /// </summary>
    public sealed class GraphScan
    {
        private readonly IReadOnlyList<string> _assets;
        private readonly Func<string, IEnumerable<string>> _dependencies;
        private int _next;

        public GraphScan(IReadOnlyList<string> assets, Func<string, IEnumerable<string>> dependencies)
        {
            _assets = assets ?? throw new ArgumentNullException(nameof(assets));
            _dependencies = dependencies ?? throw new ArgumentNullException(nameof(dependencies));
            Graph = new AssetGraph();
        }

        public AssetGraph Graph { get; }

        public int Total => _assets.Count;

        public int Done => _next;

        public bool IsComplete => _next >= _assets.Count;

        public float Progress => Total == 0 ? 1f : (float)_next / Total;

        /// <summary>Reads assets for about <paramref name="budgetMilliseconds"/>, at least one. Returns true when all are read.</summary>
        public bool Step(int budgetMilliseconds)
        {
            var watch = Stopwatch.StartNew();
            while (_next < _assets.Count)
            {
                var path = _assets[_next++];
                Graph.Add(path, _dependencies(path));
                if (watch.ElapsedMilliseconds >= budgetMilliseconds)
                {
                    break;
                }
            }

            return IsComplete;
        }
    }

    public sealed class DuplicateCandidate
    {
        public DuplicateCandidate(string path, long size)
        {
            Path = path;
            Size = size;
        }

        public string Path { get; }

        public long Size { get; }
    }

    /// <summary>Files with exactly the same content.</summary>
    public sealed class DuplicateGroup
    {
        public DuplicateGroup(long size, IReadOnlyList<string> paths)
        {
            Size = size;
            Paths = paths;
        }

        public long Size { get; }

        public IReadOnlyList<string> Paths { get; }

        /// <summary>What the extra copies take: the size times every copy but one.</summary>
        public long WastedBytes => Size * (Paths.Count - 1);
    }

    /// <summary>
    /// Finds duplicate files. Only files that share a size are read, and a few at a time. The hash function is given by the
    /// caller, so the logic does not touch the disk.
    /// </summary>
    public sealed class DuplicateScan
    {
        private readonly Func<string, string> _hash;
        private readonly List<DuplicateCandidate> _queue = new List<DuplicateCandidate>();
        private readonly Dictionary<string, List<string>> _byContent = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        private readonly Dictionary<string, long> _sizes = new Dictionary<string, long>(StringComparer.Ordinal);
        private int _next;
        private List<DuplicateGroup> _groups;

        public DuplicateScan(IEnumerable<DuplicateCandidate> candidates, Func<string, string> hash, long minimumSize)
        {
            _hash = hash ?? throw new ArgumentNullException(nameof(hash));

            var bySize = new Dictionary<long, List<DuplicateCandidate>>();
            if (candidates != null)
            {
                foreach (var candidate in candidates)
                {
                    if (candidate == null || candidate.Size <= 0 || candidate.Size < minimumSize)
                    {
                        continue;
                    }

                    if (!bySize.TryGetValue(candidate.Size, out var list))
                    {
                        list = new List<DuplicateCandidate>();
                        bySize[candidate.Size] = list;
                    }

                    list.Add(candidate);
                }
            }

            foreach (var pair in bySize)
            {
                if (pair.Value.Count > 1)
                {
                    _queue.AddRange(pair.Value);
                }
            }

            _queue.Sort((a, b) => string.CompareOrdinal(a.Path, b.Path));
        }

        public int Total => _queue.Count;

        public int Done => _next;

        public bool IsComplete => _next >= _queue.Count;

        public float Progress => Total == 0 ? 1f : (float)_next / Total;

        /// <summary>The groups of identical files, the most wasteful first. Empty until the scan is complete.</summary>
        public IReadOnlyList<DuplicateGroup> Groups => _groups ?? (IReadOnlyList<DuplicateGroup>)Array.Empty<DuplicateGroup>();

        public bool Step(int budgetMilliseconds)
        {
            var watch = Stopwatch.StartNew();
            while (_next < _queue.Count)
            {
                var candidate = _queue[_next++];
                var hash = _hash(candidate.Path);
                if (!string.IsNullOrEmpty(hash))
                {
                    var key = candidate.Size.ToString(CultureInfo.InvariantCulture) + ":" + hash;
                    if (!_byContent.TryGetValue(key, out var paths))
                    {
                        paths = new List<string>();
                        _byContent[key] = paths;
                    }

                    paths.Add(candidate.Path);
                    _sizes[key] = candidate.Size;
                }

                if (watch.ElapsedMilliseconds >= budgetMilliseconds)
                {
                    break;
                }
            }

            if (IsComplete && _groups == null)
            {
                _groups = BuildGroups();
            }

            return IsComplete;
        }

        private List<DuplicateGroup> BuildGroups()
        {
            var groups = new List<DuplicateGroup>();
            foreach (var pair in _byContent)
            {
                if (pair.Value.Count > 1)
                {
                    pair.Value.Sort(StringComparer.OrdinalIgnoreCase);
                    groups.Add(new DuplicateGroup(_sizes[pair.Key], pair.Value));
                }
            }

            groups.Sort((a, b) =>
            {
                var byWaste = b.WastedBytes.CompareTo(a.WastedBytes);
                return byWaste != 0 ? byWaste : string.CompareOrdinal(a.Paths[0], b.Paths[0]);
            });
            return groups;
        }
    }

    public static class ExplorerFormat
    {
        public static string Size(long bytes)
        {
            if (bytes < 0)
            {
                bytes = 0;
            }

            const double Kilo = 1024d;
            if (bytes < Kilo)
            {
                return bytes.ToString(CultureInfo.InvariantCulture) + " B";
            }

            var units = new[] { "KB", "MB", "GB", "TB" };
            var value = bytes / Kilo;
            var unit = 0;
            while (value >= Kilo && unit < units.Length - 1)
            {
                value /= Kilo;
                unit++;
            }

            return value.ToString("0.#", CultureInfo.InvariantCulture) + " " + units[unit];
        }

        public static string NameOf(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            var slash = path.LastIndexOf('/');
            return slash >= 0 ? path.Substring(slash + 1) : path;
        }

        public static string FolderOf(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            var slash = path.LastIndexOf('/');
            return slash > 0 ? path.Substring(0, slash) : string.Empty;
        }
    }
}
