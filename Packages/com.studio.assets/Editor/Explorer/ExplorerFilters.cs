using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.ProjectExplorer
{
    /// <summary>
    /// What the Project Explorer leaves out of its answers, and what it treats as always in use. Both are about assets that
    /// Unity or the game reach without a reference the editor can see.
    /// </summary>
    public sealed class ExplorerFilters
    {
        public static readonly string[] DefaultExtensions =
        {
            ".cs", ".asmdef", ".asmref", ".dll", ".so", ".a", ".dylib", ".bundle", ".jslib", ".jspre", ".rsp", ".md", ".pdf",
        };

        public static readonly string[] DefaultFolders =
        {
            "Editor", "Plugins", "Gizmos", "Editor Default Resources", "Settings",
        };

        private readonly HashSet<string> _extensions;
        private readonly HashSet<string> _folders;
        private readonly List<string> _extraRoots;

        public ExplorerFilters(IEnumerable<string> ignoredExtensions, IEnumerable<string> ignoredFolders, IEnumerable<string> extraRoots)
        {
            _extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (ignoredExtensions != null)
            {
                foreach (var extension in ignoredExtensions)
                {
                    if (!string.IsNullOrWhiteSpace(extension))
                    {
                        var trimmed = extension.Trim();
                        _extensions.Add(trimmed.StartsWith(".", StringComparison.Ordinal) ? trimmed : "." + trimmed);
                    }
                }
            }

            _folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (ignoredFolders != null)
            {
                foreach (var folder in ignoredFolders)
                {
                    if (!string.IsNullOrWhiteSpace(folder))
                    {
                        _folders.Add(folder.Trim().Trim('/'));
                    }
                }
            }

            _extraRoots = new List<string>();
            if (extraRoots != null)
            {
                foreach (var root in extraRoots)
                {
                    if (!string.IsNullOrWhiteSpace(root))
                    {
                        _extraRoots.Add(root.Trim().Replace('\\', '/').TrimEnd('/'));
                    }
                }
            }
        }

        public static ExplorerFilters Defaults() => new ExplorerFilters(DefaultExtensions, DefaultFolders, null);

        /// <summary>True when the asset has an ignored extension or sits in an ignored folder, at any depth.</summary>
        public bool IsIgnored(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return true;
            }

            var segments = path.Replace('\\', '/').Split('/');
            var file = segments[segments.Length - 1];
            var dot = file.LastIndexOf('.');
            if (dot >= 0 && _extensions.Contains(file.Substring(dot)))
            {
                return true;
            }

            for (var i = 0; i < segments.Length - 1; i++)
            {
                if (_folders.Contains(segments[i]))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// True for what is always considered used: anything in a <c>Resources</c> folder (loaded by name), in
        /// <c>StreamingAssets</c>, and anything under one of the extra roots.
        /// </summary>
        public bool IsRoot(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            var normalized = path.Replace('\\', '/');
            if (normalized.IndexOf("/Resources/", StringComparison.OrdinalIgnoreCase) >= 0
                || normalized.StartsWith("Assets/StreamingAssets/", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            foreach (var root in _extraRoots)
            {
                if (string.Equals(normalized, root, StringComparison.OrdinalIgnoreCase)
                    || normalized.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }

    public static class UnusedAssetFinder
    {
        /// <summary>
        /// The assets that nothing in the build can reach. <paramref name="roots"/> are what the build starts from (scenes);
        /// everything the filters mark as a root counts as used too, and ignored assets are never reported.
        /// </summary>
        public static List<string> Find(IEnumerable<string> assets, AssetGraph graph, IEnumerable<string> roots, ExplorerFilters filters)
        {
            if (graph == null)
            {
                throw new ArgumentNullException(nameof(graph));
            }

            if (filters == null)
            {
                throw new ArgumentNullException(nameof(filters));
            }

            var all = new List<string>();
            if (assets != null)
            {
                all.AddRange(assets);
            }

            var startingPoints = new List<string>();
            if (roots != null)
            {
                startingPoints.AddRange(roots);
            }

            foreach (var path in all)
            {
                if (filters.IsRoot(path))
                {
                    startingPoints.Add(path);
                }
            }

            var reached = graph.Reachable(startingPoints);
            var unused = new List<string>();
            foreach (var path in all)
            {
                if (!reached.Contains(path) && !filters.IsIgnored(path))
                {
                    unused.Add(path);
                }
            }

            unused.Sort(StringComparer.OrdinalIgnoreCase);
            return unused;
        }
    }
}
