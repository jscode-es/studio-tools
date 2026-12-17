using System;
using System.Collections.Generic;

namespace Studio.Editor.Core
{
    /// <summary>A named set of values that a tool saved so the user can bring it back, stored as the tool's own JSON.</summary>
    [Serializable]
    public sealed class StudioPreset
    {
        public string Name;
        public string Json;
    }

    /// <summary>
    /// What one tool remembers for the user: the things it opened last, the ones marked as favourites and the presets it
    /// saved. Plain C# with no editor calls, so the rules (most recent first, no duplicates, limits, names that cannot
    /// repeat) are tested without Unity. <see cref="StudioToolStateStore"/> keeps it on disk.
    /// </summary>
    [Serializable]
    public sealed class StudioToolState
    {
        public const int MaxRecents = 12;
        public const int MaxPresets = 50;
        public const int MaxPresetNameLength = 60;

        public string ToolId = string.Empty;
        public List<string> Recents = new List<string>();
        public List<string> Favorites = new List<string>();
        public List<StudioPreset> Presets = new List<StudioPreset>();

        public StudioToolState()
        {
        }

        public StudioToolState(string toolId)
        {
            ToolId = toolId ?? string.Empty;
        }

        // ---- Recents ----

        /// <summary>Marks <paramref name="item"/> as the one used last. It moves to the front and the list keeps the newest <see cref="MaxRecents"/>.</summary>
        public void Touch(string item)
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                return;
            }

            RemoveRecent(item);
            Recents.Insert(0, item);
            if (Recents.Count > MaxRecents)
            {
                Recents.RemoveRange(MaxRecents, Recents.Count - MaxRecents);
            }
        }

        public bool RemoveRecent(string item)
        {
            return RemoveFrom(Recents, item);
        }

        public void ClearRecents()
        {
            Recents.Clear();
        }

        // ---- Favourites ----

        public bool IsFavorite(string item)
        {
            return IndexOf(Favorites, item) >= 0;
        }

        /// <summary>Adds the item to the favourites, or removes it. Returns true when it is a favourite afterwards.</summary>
        public bool ToggleFavorite(string item)
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                return false;
            }

            if (RemoveFrom(Favorites, item))
            {
                return false;
            }

            Favorites.Add(item);
            return true;
        }

        // ---- Presets ----

        /// <summary>The name a preset is stored under: trimmed and cut to <see cref="MaxPresetNameLength"/>. Empty when it is not usable.</summary>
        public static string NormalizePresetName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            var trimmed = name.Trim();
            return trimmed.Length > MaxPresetNameLength ? trimmed.Substring(0, MaxPresetNameLength).TrimEnd() : trimmed;
        }

        /// <summary>
        /// Saves the preset, replacing one with the same name (letter case is ignored). Returns false when the name is empty,
        /// the values are empty or there is no room for a new one. <paramref name="replaced"/> tells whether it overwrote.
        /// </summary>
        public bool SavePreset(string name, string json, out bool replaced)
        {
            replaced = false;
            var normalized = NormalizePresetName(name);
            if (normalized.Length == 0 || string.IsNullOrEmpty(json))
            {
                return false;
            }

            var index = PresetIndex(normalized);
            if (index >= 0)
            {
                Presets[index].Name = normalized;
                Presets[index].Json = json;
                replaced = true;
                return true;
            }

            if (Presets.Count >= MaxPresets)
            {
                return false;
            }

            Presets.Add(new StudioPreset { Name = normalized, Json = json });
            return true;
        }

        public bool DeletePreset(string name)
        {
            var index = PresetIndex(NormalizePresetName(name));
            if (index < 0)
            {
                return false;
            }

            Presets.RemoveAt(index);
            return true;
        }

        public bool TryGetPreset(string name, out string json)
        {
            var index = PresetIndex(NormalizePresetName(name));
            json = index >= 0 ? Presets[index].Json : null;
            return index >= 0;
        }

        /// <summary>The names of the presets, in alphabetical order.</summary>
        public List<string> PresetNames()
        {
            var names = new List<string>(Presets.Count);
            foreach (var preset in Presets)
            {
                if (preset != null && !string.IsNullOrEmpty(preset.Name))
                {
                    names.Add(preset.Name);
                }
            }

            names.Sort(StringComparer.OrdinalIgnoreCase);
            return names;
        }

        /// <summary>Repairs what a hand-edited or older file may leave null, and drops entries that cannot be used.</summary>
        public void Normalize()
        {
            ToolId = ToolId ?? string.Empty;
            Recents = Recents ?? new List<string>();
            Favorites = Favorites ?? new List<string>();
            Presets = Presets ?? new List<StudioPreset>();
            Recents.RemoveAll(string.IsNullOrWhiteSpace);
            Favorites.RemoveAll(string.IsNullOrWhiteSpace);
            Presets.RemoveAll(preset => preset == null || NormalizePresetName(preset.Name).Length == 0 || string.IsNullOrEmpty(preset.Json));
            if (Recents.Count > MaxRecents)
            {
                Recents.RemoveRange(MaxRecents, Recents.Count - MaxRecents);
            }
        }

        private int PresetIndex(string normalizedName)
        {
            if (normalizedName.Length == 0)
            {
                return -1;
            }

            for (var i = 0; i < Presets.Count; i++)
            {
                if (Presets[i] != null && string.Equals(Presets[i].Name, normalizedName, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        private static int IndexOf(List<string> list, string item)
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                return -1;
            }

            for (var i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], item, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool RemoveFrom(List<string> list, string item)
        {
            var index = IndexOf(list, item);
            if (index < 0)
            {
                return false;
            }

            list.RemoveAt(index);
            return true;
        }
    }

    /// <summary>Everything the user's tools remember, in one file.</summary>
    [Serializable]
    public sealed class StudioToolStateFile
    {
        public List<StudioToolState> Tools = new List<StudioToolState>();

        /// <summary>The state of a tool. It is created the first time it is asked for.</summary>
        public StudioToolState Get(string toolId)
        {
            toolId = toolId ?? string.Empty;
            foreach (var tool in Tools)
            {
                if (tool != null && string.Equals(tool.ToolId, toolId, StringComparison.Ordinal))
                {
                    return tool;
                }
            }

            var created = new StudioToolState(toolId);
            Tools.Add(created);
            return created;
        }

        public void Normalize()
        {
            Tools = Tools ?? new List<StudioToolState>();
            Tools.RemoveAll(tool => tool == null || string.IsNullOrEmpty(tool.ToolId));
            foreach (var tool in Tools)
            {
                tool.Normalize();
            }
        }
    }
}
