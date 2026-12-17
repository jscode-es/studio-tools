using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    public enum PrefabPainterMode
    {
        /// <summary>The painter does nothing; the scene view behaves as usual.</summary>
        Off,

        /// <summary>Click and drag to scatter prefabs inside a brush. Shift erases.</summary>
        Brush,

        /// <summary>Click to place one prefab at a time, snapped to the grid.</summary>
        Place
    }

    /// <summary>What the Prefab Painter is doing right now: the mode, the palette and which of its prefabs are in use.</summary>
    public static class PrefabPainterState
    {
        /// <summary>Raised when the mode, the palette or the set of prefabs in use changes.</summary>
        public static event Action Changed;

        private static readonly HashSet<GameObject> s_disabled = new HashSet<GameObject>();
        private static PrefabPainterMode s_mode;
        private static PrefabPalette s_palette;

        public static PrefabPainterMode Mode => s_mode;

        public static PrefabPalette Palette => s_palette;

        public static void SetMode(PrefabPainterMode mode)
        {
            if (mode != PrefabPainterMode.Off && s_palette == null)
            {
                mode = PrefabPainterMode.Off;
            }

            s_mode = mode;
            RaiseChanged();
            SceneView.RepaintAll();
        }

        public static void SetPalette(PrefabPalette palette)
        {
            if (s_palette == palette)
            {
                return;
            }

            s_palette = palette;
            s_disabled.Clear();
            if (palette == null)
            {
                s_mode = PrefabPainterMode.Off;
            }

            Remember(palette);
            RaiseChanged();
        }

        /// <summary>Whether a prefab takes part in painting. Every prefab of a palette starts in use.</summary>
        public static bool IsInUse(GameObject prefab)
        {
            return prefab != null && !s_disabled.Contains(prefab);
        }

        public static void ToggleInUse(GameObject prefab)
        {
            if (prefab == null)
            {
                return;
            }

            if (!s_disabled.Remove(prefab))
            {
                s_disabled.Add(prefab);
            }

            RaiseChanged();
        }

        /// <summary>The items of the palette that are in use and still have a prefab.</summary>
        public static List<PrefabPalette.Item> ItemsInUse()
        {
            var result = new List<PrefabPalette.Item>();
            if (s_palette == null)
            {
                return result;
            }

            foreach (var item in s_palette.ValidItems())
            {
                if (IsInUse(item.Prefab))
                {
                    result.Add(item);
                }
            }

            return result;
        }

        /// <summary>Brings back the palette used last time in this project.</summary>
        public static void Restore()
        {
            if (s_palette != null)
            {
                return;
            }

            var guid = EditorPrefs.GetString(PrefsKey(), string.Empty);
            if (string.IsNullOrEmpty(guid))
            {
                return;
            }

            var palette = AssetDatabase.LoadAssetAtPath<PrefabPalette>(AssetDatabase.GUIDToAssetPath(guid));
            if (palette != null)
            {
                s_palette = palette;
            }
        }

        public static void NotifyChanged() => RaiseChanged();

        private static void Remember(PrefabPalette palette)
        {
            if (palette == null)
            {
                return;
            }

            EditorPrefs.SetString(PrefsKey(), AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(palette)));
        }

        private static string PrefsKey() => "Studio.PrefabPainter.Palette." + Hash128.Compute(Application.dataPath);

        private static void RaiseChanged() => Changed?.Invoke();
    }
}
