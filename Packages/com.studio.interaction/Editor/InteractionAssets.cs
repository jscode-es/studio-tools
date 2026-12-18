using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.InteractionSystem
{
    /// <summary>
    /// The project assets the prompt needs. It shares the Panel Settings of the UI Kit when they exist (same path), and
    /// creates them the same way otherwise, without referencing the UI Kit module.
    /// </summary>
    internal static class InteractionAssets
    {
        public const string UiRoot = "Assets/_Project/UI";
        public const string PanelSettingsPath = UiRoot + "/StudioPanelSettings.asset";
        public const string UiKitThemeSheetPath = "Packages/com.studio.uikit/Runtime/Styles/StudioKit.uss";
        public const string UiKitRuntimeThemePath = "Packages/com.studio.uikit/Runtime/Theme/StudioRuntimeTheme.tss";

        /// <summary>The style sheet of the UI Kit, or null when it is not installed.</summary>
        public static StyleSheet LoadUiKitSheet()
        {
            return AssetDatabase.LoadAssetAtPath<StyleSheet>(UiKitThemeSheetPath);
        }

        public static PanelSettings EnsurePanelSettings()
        {
            var existing = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(UiRoot);
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            settings.themeStyleSheet = FindTheme();
            AssetDatabase.CreateAsset(settings, PanelSettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        private static ThemeStyleSheet FindTheme()
        {
            var uiKit = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(UiKitRuntimeThemePath);
            if (uiKit != null)
            {
                return uiKit;
            }

            var guids = AssetDatabase.FindAssets("UnityDefaultRuntimeTheme t:ThemeStyleSheet");
            return guids.Length > 0
                ? AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(AssetDatabase.GUIDToAssetPath(guids[0]))
                : null;
        }

        internal static void EnsureFolder(string assetPath)
        {
            var parts = assetPath.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
