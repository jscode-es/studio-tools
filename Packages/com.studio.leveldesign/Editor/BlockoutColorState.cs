using System;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>
    /// The colour the Blockout Kit is working with: the thumbnails show it and every new piece gets it. It starts as the
    /// base grey of the project and is remembered per user and per project, so it never lands in version control.
    /// </summary>
    public static class BlockoutColorState
    {
        private const float Tolerance = 0.002f;

        /// <summary>Raised after the working colour changes.</summary>
        public static event Action Changed;

        /// <summary>The working colour. It is always opaque; zones and triggers apply their own opacity.</summary>
        public static Color Current
        {
            get
            {
                var stored = EditorPrefs.GetString(PrefsKey(), string.Empty);
                if (!string.IsNullOrEmpty(stored) && ColorUtility.TryParseHtmlString("#" + stored, out var colour))
                {
                    return new Color(colour.r, colour.g, colour.b, 1f);
                }

                return BlockoutSettings.instance.BaseColor;
            }
        }

        /// <summary>True when the colour is the base grey, which new pieces follow instead of storing their own.</summary>
        public static bool IsBase(Color colour)
        {
            return AreClose(colour, BlockoutSettings.instance.BaseColor);
        }

        public static bool IsCurrent(Color colour)
        {
            return AreClose(colour, Current);
        }

        public static void Set(Color colour)
        {
            if (IsBase(colour))
            {
                Reset();
                return;
            }

            EditorPrefs.SetString(PrefsKey(), ColorUtility.ToHtmlStringRGB(colour));
            Changed?.Invoke();
        }

        /// <summary>Goes back to the base grey.</summary>
        public static void Reset()
        {
            EditorPrefs.DeleteKey(PrefsKey());
            Changed?.Invoke();
        }

        private static bool AreClose(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < Tolerance && Mathf.Abs(a.g - b.g) < Tolerance && Mathf.Abs(a.b - b.b) < Tolerance;
        }

        private static string PrefsKey()
        {
            return "Studio.Blockout.Colour." + Hash128.Compute(Application.dataPath);
        }
    }
}
