using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.SceneLoading
{
    /// <summary>One line of the Build Settings scene list.</summary>
    public readonly struct BuildEntry
    {
        public BuildEntry(string path, bool enabled)
        {
            Path = path ?? string.Empty;
            Enabled = enabled;
        }

        public string Path { get; }

        public bool Enabled { get; }
    }

    /// <summary>
    /// What it takes to make the Build Settings list the scenes the groups need: scenes that are missing are added, disabled
    /// ones are enabled and the Bootstrap scene goes first (index 0 is the scene a build starts with). Nothing is removed:
    /// scenes the groups do not use are kept, because the project may load them some other way. It is plain C#, so it can be
    /// tested without touching the Build Settings.
    /// </summary>
    public sealed class BuildSettingsPlan
    {
        private readonly List<BuildEntry> _result = new List<BuildEntry>();
        private readonly List<string> _added = new List<string>();
        private readonly List<string> _enabled = new List<string>();
        private readonly List<string> _missingFiles = new List<string>();

        private BuildSettingsPlan()
        {
        }

        /// <summary>The list as it should be after the sync.</summary>
        public IReadOnlyList<BuildEntry> Result => _result;

        /// <summary>Scenes that are not in the Build Settings and will be added.</summary>
        public IReadOnlyList<string> Added => _added;

        /// <summary>Scenes that are in the list but disabled and will be enabled.</summary>
        public IReadOnlyList<string> Enabled => _enabled;

        /// <summary>Entries whose scene file no longer exists. They are kept in the list: remove them in the Build Settings.</summary>
        public IReadOnlyList<string> MissingFiles => _missingFiles;

        /// <summary>True when the Bootstrap scene will be moved to the first place.</summary>
        public bool BootstrapMoved { get; private set; }

        public bool HasChanges => _added.Count > 0 || _enabled.Count > 0 || BootstrapMoved;

        /// <param name="current">The Build Settings list now.</param>
        /// <param name="required">Scenes the groups, the persistent scenes and the Bootstrap scene use.</param>
        /// <param name="bootstrap">The Bootstrap scene, or empty when there is none.</param>
        /// <param name="existingScenes">Every scene file of the project, to spot entries that point nowhere.</param>
        public static BuildSettingsPlan Build(
            IReadOnlyList<BuildEntry> current,
            IReadOnlyList<string> required,
            string bootstrap,
            IReadOnlyCollection<string> existingScenes)
        {
            var plan = new BuildSettingsPlan();
            var existing = new HashSet<string>(existingScenes ?? new List<string>(), StringComparer.Ordinal);

            for (var i = 0; i < current.Count; i++)
            {
                plan._result.Add(current[i]);
                if (existingScenes != null && !existing.Contains(current[i].Path))
                {
                    plan._missingFiles.Add(current[i].Path);
                }
            }

            var wanted = new List<string>();
            if (!string.IsNullOrEmpty(bootstrap))
            {
                wanted.Add(bootstrap);
            }

            if (required != null)
            {
                for (var i = 0; i < required.Count; i++)
                {
                    if (!string.IsNullOrEmpty(required[i]) && !wanted.Contains(required[i]))
                    {
                        wanted.Add(required[i]);
                    }
                }
            }

            for (var i = 0; i < wanted.Count; i++)
            {
                var index = plan.IndexOf(wanted[i]);
                if (index < 0)
                {
                    plan._result.Add(new BuildEntry(wanted[i], true));
                    plan._added.Add(wanted[i]);
                }
                else if (!plan._result[index].Enabled)
                {
                    plan._result[index] = new BuildEntry(wanted[i], true);
                    plan._enabled.Add(wanted[i]);
                }
            }

            if (!string.IsNullOrEmpty(bootstrap))
            {
                var index = plan.IndexOf(bootstrap);
                if (index > 0)
                {
                    var entry = plan._result[index];
                    plan._result.RemoveAt(index);
                    plan._result.Insert(0, entry);
                    plan.BootstrapMoved = true;
                }
            }

            return plan;
        }

        private int IndexOf(string path)
        {
            for (var i = 0; i < _result.Count; i++)
            {
                if (string.Equals(_result[i].Path, path, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
