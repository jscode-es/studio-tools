using System;
using System.Collections.Generic;

namespace Studio.Editor.Core
{
    /// <summary>One shortcut of a tool, as the Shortcuts window shows it.</summary>
    public readonly struct StudioShortcut
    {
        private readonly string _tool;
        private readonly string _keys;
        private readonly string _description;

        public StudioShortcut(string tool, string keys, string description)
        {
            _tool = tool ?? string.Empty;
            _keys = keys ?? string.Empty;
            _description = description ?? string.Empty;
        }

        /// <summary>The tool the shortcut belongs to, as the user knows it ("Prefab Painter").</summary>
        public string Tool => _tool ?? string.Empty;

        /// <summary>The keys or mouse actions ("Shift + drag").</summary>
        public string Keys => _keys ?? string.Empty;

        /// <summary>What it does, in one short sentence.</summary>
        public string Description => _description ?? string.Empty;

        public bool IsValid => Tool.Trim().Length > 0 && Keys.Trim().Length > 0 && Description.Trim().Length > 0;
    }

    /// <summary>
    /// Implement it in a module to list the shortcuts of its tools in <c>Studio &gt; Help &gt; Shortcuts</c>. The class
    /// needs a public parameterless constructor and is found automatically, like a module.
    /// </summary>
    public interface IStudioShortcutSource
    {
        IEnumerable<StudioShortcut> GetShortcuts();
    }

    /// <summary>Gathers the shortcuts of every source, without duplicates, ordered by tool.</summary>
    public static class StudioShortcuts
    {
        public static List<StudioShortcut> Discover()
        {
            var sources = StudioTypeDiscovery.CreateInstances<IStudioShortcutSource>(
                message => StudioLog.Warning("Shortcut source " + message));
            return Collect(sources, message => StudioLog.Warning(message));
        }

        /// <summary>
        /// Shortcuts that are incomplete, repeated or come from a source that throws are left out, and a source that
        /// throws does not stop the others. The result is ordered by tool and then by description.
        /// </summary>
        public static List<StudioShortcut> Collect(IEnumerable<IStudioShortcutSource> sources, Action<string> report = null)
        {
            var result = new List<StudioShortcut>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (sources == null)
            {
                return result;
            }

            foreach (var source in sources)
            {
                if (source == null)
                {
                    continue;
                }

                IEnumerable<StudioShortcut> shortcuts;
                try
                {
                    shortcuts = source.GetShortcuts();
                    if (shortcuts == null)
                    {
                        continue;
                    }

                    foreach (var shortcut in shortcuts)
                    {
                        if (!shortcut.IsValid)
                        {
                            report?.Invoke("A shortcut of " + source.GetType().Name + " was left out because the tool, the keys or the description is empty.");
                            continue;
                        }

                        if (seen.Add(shortcut.Tool.Trim() + "\n" + shortcut.Keys.Trim() + "\n" + shortcut.Description.Trim()))
                        {
                            result.Add(shortcut);
                        }
                    }
                }
                catch (Exception exception)
                {
                    report?.Invoke("The shortcuts of " + source.GetType().Name + " could not be read: " + exception.Message);
                }
            }

            result.Sort((a, b) =>
            {
                var byTool = string.Compare(a.Tool, b.Tool, StringComparison.OrdinalIgnoreCase);
                return byTool != 0 ? byTool : string.Compare(a.Description, b.Description, StringComparison.OrdinalIgnoreCase);
            });
            return result;
        }

        /// <summary>The shortcuts whose tool, keys or description contain every word of the query.</summary>
        public static List<StudioShortcut> Filter(IEnumerable<StudioShortcut> shortcuts, string query)
        {
            var result = new List<StudioShortcut>();
            if (shortcuts == null)
            {
                return result;
            }

            foreach (var shortcut in shortcuts)
            {
                if (StudioTextFilter.Matches(query, shortcut.Tool, shortcut.Keys, shortcut.Description))
                {
                    result.Add(shortcut);
                }
            }

            return result;
        }
    }
}
