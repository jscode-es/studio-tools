using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.UiKit
{
    /// <summary>The project files the UI Kit owns: the theme overrides and the shared Panel Settings.</summary>
    public static class UiKitProject
    {
        public const string UiRoot = "Assets/_Project/UI";
        public const string ThemeFolder = UiRoot + "/Theme";
        public const string ScreensFolder = UiRoot + "/Screens";
        public const string OverridesPath = ThemeFolder + "/StudioThemeOverrides.uss";
        public const string PanelSettingsPath = UiRoot + "/StudioPanelSettings.asset";
        public const string RuntimeThemePath = "Packages/com.studio.uikit/Runtime/Theme/StudioRuntimeTheme.tss";

        private static readonly UTF8Encoding s_utf8NoBom = new UTF8Encoding(false);

        /// <summary>Creates every missing folder of an <c>Assets/...</c> path.</summary>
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

        public static string ToDiskPath(string assetPath)
        {
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, assetPath);
        }

        /// <summary>The overrides saved in the project. Empty when the file does not exist yet.</summary>
        public static Dictionary<string, string> ReadOverrides()
        {
            var path = ToDiskPath(OverridesPath);
            return File.Exists(path) ? UiThemeStyle.Parse(File.ReadAllText(path)) : new Dictionary<string, string>();
        }

        /// <summary>Writes the overrides file, keeping anything the team wrote outside the markers.</summary>
        public static void WriteOverrides(IReadOnlyDictionary<string, string> values)
        {
            EnsureFolder(ThemeFolder);
            var path = ToDiskPath(OverridesPath);
            var existing = File.Exists(path) ? File.ReadAllText(path) : string.Empty;
            File.WriteAllText(path, UiThemeStyle.Merge(existing, values), s_utf8NoBom);
            AssetDatabase.ImportAsset(OverridesPath, ImportAssetOptions.ForceUpdate);
        }

        /// <summary>Makes sure the overrides file exists, so the generated screens can reference it.</summary>
        public static void EnsureOverridesFile()
        {
            if (!File.Exists(ToDiskPath(OverridesPath)))
            {
                WriteOverrides(new Dictionary<string, string>());
            }
        }

        /// <summary>The shared Panel Settings (1920x1080 reference, scale with screen size), created on first use.</summary>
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
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(RuntimeThemePath);
            AssetDatabase.CreateAsset(settings, PanelSettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }
    }
}
