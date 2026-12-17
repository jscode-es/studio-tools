using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.ProjectExplorer
{
    /// <summary>Which asset uses which: the references between the assets of a project, in both directions.</summary>
    public sealed class AssetGraph
    {
        private static readonly IReadOnlyCollection<string> s_empty = Array.Empty<string>();

        private readonly Dictionary<string, HashSet<string>> _uses = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        private readonly Dictionary<string, HashSet<string>> _usedBy = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        /// <summary>How many assets have been added, whether or not they use anything.</summary>
        public int AssetCount => _uses.Count;

        public bool Contains(string path) => path != null && _uses.ContainsKey(path);

        /// <summary>Records what <paramref name="path"/> uses. An asset never uses itself.</summary>
        public void Add(string path, IEnumerable<string> dependencies)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("The asset path cannot be empty.", nameof(path));
            }

            if (!_uses.TryGetValue(path, out var uses))
            {
                uses = new HashSet<string>(StringComparer.Ordinal);
                _uses[path] = uses;
            }

            if (dependencies == null)
            {
                return;
            }

            foreach (var dependency in dependencies)
            {
                if (string.IsNullOrEmpty(dependency) || string.Equals(dependency, path, StringComparison.Ordinal))
                {
                    continue;
                }

                uses.Add(dependency);
                if (!_usedBy.TryGetValue(dependency, out var users))
                {
                    users = new HashSet<string>(StringComparer.Ordinal);
                    _usedBy[dependency] = users;
                }

                users.Add(path);
            }
        }

        /// <summary>What the asset uses directly.</summary>
        public IReadOnlyCollection<string> Uses(string path)
        {
            return path != null && _uses.TryGetValue(path, out var uses) ? uses : s_empty;
        }

        /// <summary>The assets that use this one directly.</summary>
        public IReadOnlyCollection<string> UsedBy(string path)
        {
            return path != null && _usedBy.TryGetValue(path, out var users) ? users : s_empty;
        }

        /// <summary>Every asset that can be reached from the roots by following references, the roots included.</summary>
        public HashSet<string> Reachable(IEnumerable<string> roots)
        {
            var reached = new HashSet<string>(StringComparer.Ordinal);
            var pending = new Stack<string>();
            if (roots != null)
            {
                foreach (var root in roots)
                {
                    if (!string.IsNullOrEmpty(root) && reached.Add(root))
                    {
                        pending.Push(root);
                    }
                }
            }

            while (pending.Count > 0)
            {
                var current = pending.Pop();
                if (!_uses.TryGetValue(current, out var uses))
                {
                    continue;
                }

                foreach (var next in uses)
                {
                    if (reached.Add(next))
                    {
                        pending.Push(next);
                    }
                }
            }

            return reached;
        }
    }
}
