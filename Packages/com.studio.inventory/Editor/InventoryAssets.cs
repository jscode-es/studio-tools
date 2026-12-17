using System.Collections.Generic;
using Studio.Runtime.Items;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.InventorySystem
{
    /// <summary>The project files the Inventory owns: the item database, the items and the shared Panel Settings.</summary>
    internal static class InventoryAssets
    {
        public const string ResourcesFolder = "Assets/_Project/Resources";
        public const string DatabasePath = ResourcesFolder + "/" + ItemDatabase.ResourceName + ".asset";
        public const string ItemsFolder = "Assets/_Project/Data/Items";
        public const string UiRoot = "Assets/_Project/UI";
        public const string PanelSettingsPath = UiRoot + "/StudioPanelSettings.asset";
        public const string UiKitThemeSheetPath = "Packages/com.studio.uikit/Runtime/Styles/StudioKit.uss";
        public const string UiKitRuntimeThemePath = "Packages/com.studio.uikit/Runtime/Theme/StudioRuntimeTheme.tss";

        /// <summary>The database of the project, or null when it has not been created yet.</summary>
        public static ItemDatabase FindDatabase()
        {
            var atDefault = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabasePath);
            if (atDefault != null)
            {
                return atDefault;
            }

            var guids = AssetDatabase.FindAssets("t:ItemDatabase");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<ItemDatabase>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        public static ItemDatabase EnsureDatabase()
        {
            var existing = FindDatabase();
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ResourcesFolder);
            var database = ScriptableObject.CreateInstance<ItemDatabase>();
            AssetDatabase.CreateAsset(database, DatabasePath);
            AssetDatabase.SaveAssets();
            return database;
        }

        public static List<ItemDefinition> FindAllItems()
        {
            var items = new List<ItemDefinition>();
            var guids = AssetDatabase.FindAssets("t:ItemDefinition");
            for (var i = 0; i < guids.Length; i++)
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (item != null)
                {
                    items.Add(item);
                }
            }

            return items;
        }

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

        public static void EnsureFolder(string assetPath)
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
    }
}
