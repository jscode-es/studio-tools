using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Runtime.Dialogue
{
    /// <summary>What the dialogue view and the quest tracker share: style sheets and a fallback for Panel Settings.</summary>
    internal static class DialogueUi
    {
        public const string BaseSheetPath = "StudioDialogue/DialogueBase";
        public const string ThemedSheetPath = "StudioDialogue/DialogueThemed";

        public static void AddSheet(VisualElement root, StyleSheet sheet)
        {
            if (sheet != null && !root.styleSheets.Contains(sheet))
            {
                root.styleSheets.Add(sheet);
            }
        }

        /// <summary>Adds the built-in look, and the UI Kit look on top when its style sheet is given.</summary>
        public static void AddSheets(VisualElement root, StyleSheet themeSheet)
        {
            AddSheet(root, Resources.Load<StyleSheet>(BaseSheetPath));
            if (themeSheet != null)
            {
                AddSheet(root, themeSheet);
                AddSheet(root, Resources.Load<StyleSheet>(ThemedSheetPath));
            }
        }

        public static PanelSettings CreatePanelSettings(string name)
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.name = name;
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            return settings;
        }
    }
}
