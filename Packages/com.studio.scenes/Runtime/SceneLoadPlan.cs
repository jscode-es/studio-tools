using System;
using System.Collections.Generic;

namespace Studio.Runtime.SceneLoading
{
    /// <summary>
    /// What has to happen to go from the scenes that are loaded now to a target group: which scenes to unload first (the
    /// ones being reloaded), which to load and which to unload afterwards. It is plain C# over scene paths, so the rules can
    /// be tested without loading any scene.
    /// </summary>
    public sealed class SceneLoadPlan
    {
        private readonly List<string> _unloadFirst = new List<string>();
        private readonly List<string> _load = new List<string>();
        private readonly List<string> _unloadAfter = new List<string>();

        private SceneLoadPlan(string main)
        {
            Main = main;
        }

        /// <summary>The scene that becomes the active scene once everything is loaded.</summary>
        public string Main { get; }

        /// <summary>Scenes that are loaded already but must be loaded again: they are unloaded before loading starts.</summary>
        public IReadOnlyList<string> UnloadFirst => _unloadFirst;

        /// <summary>Scenes to load, the main scene first.</summary>
        public IReadOnlyList<string> Load => _load;

        /// <summary>Scenes of the previous group that are not part of the new one. They go once the new ones are ready.</summary>
        public IReadOnlyList<string> UnloadAfter => _unloadAfter;

        /// <summary>Number of asynchronous steps, which is what the progress bar divides.</summary>
        public int StepCount => _unloadFirst.Count + _load.Count + _unloadAfter.Count;

        /// <param name="loaded">Paths of the scenes that are loaded now.</param>
        /// <param name="main">Path of the new main scene.</param>
        /// <param name="additive">Paths of the other scenes of the group.</param>
        /// <param name="persistent">Scenes that are never unloaded (the Bootstrap scene, for example).</param>
        /// <param name="reload">Load the group's scenes again even if they are loaded already.</param>
        public static SceneLoadPlan Build(
            IReadOnlyCollection<string> loaded,
            string main,
            IReadOnlyList<string> additive,
            IReadOnlyCollection<string> persistent,
            bool reload)
        {
            if (loaded == null)
            {
                throw new ArgumentNullException(nameof(loaded));
            }

            if (string.IsNullOrEmpty(main))
            {
                throw new ArgumentException("A group needs a main scene.", nameof(main));
            }

            var plan = new SceneLoadPlan(main);
            var wanted = new List<string> { main };
            if (additive != null)
            {
                for (var i = 0; i < additive.Count; i++)
                {
                    if (!string.IsNullOrEmpty(additive[i]) && !wanted.Contains(additive[i]))
                    {
                        wanted.Add(additive[i]);
                    }
                }
            }

            var loadedSet = new HashSet<string>(loaded, StringComparer.Ordinal);
            var persistentSet = persistent == null
                ? new HashSet<string>(StringComparer.Ordinal)
                : new HashSet<string>(persistent, StringComparer.Ordinal);

            for (var i = 0; i < wanted.Count; i++)
            {
                var path = wanted[i];
                var isLoaded = loadedSet.Contains(path);
                if (isLoaded && persistentSet.Contains(path))
                {
                    continue;
                }

                if (isLoaded && !reload)
                {
                    continue;
                }

                if (isLoaded)
                {
                    plan._unloadFirst.Add(path);
                }

                plan._load.Add(path);
            }

            foreach (var path in loaded)
            {
                if (!wanted.Contains(path) && !persistentSet.Contains(path))
                {
                    plan._unloadAfter.Add(path);
                }
            }

            return plan;
        }
    }
}
