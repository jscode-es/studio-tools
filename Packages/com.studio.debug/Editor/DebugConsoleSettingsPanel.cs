using Studio.Runtime.Diagnostics;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.DebugConsole
{
    /// <summary>The Debug Console settings as a block of UI, shared by the Project Settings page and the module window.</summary>
    internal static class DebugConsoleSettingsPanel
    {
        private static readonly string[] s_fields =
        {
            "_enabled", "_toggleKey", "_showToggleButton", "_showOverlayWhenClosed", "_showStats",
            "_showStackTraces", "_logCapacity", "_heightPercent", "_uiScale",
        };

        internal static VisualElement Create()
        {
            var container = new VisualElement();
            Fill(container);
            return container;
        }

        private static void Fill(VisualElement container)
        {
            container.Clear();

            var asset = DebugConsoleSettingsAsset.Find();
            if (asset == null)
            {
                container.Add(new HelpBox(
                    "There is no settings asset, so the console uses its defaults (key ` , everything enabled). Create one to change them.",
                    HelpBoxMessageType.Info));
                var create = new Button(() =>
                {
                    DebugConsoleSettingsAsset.FindOrCreate();
                    Fill(container);
                })
                {
                    text = "Create settings asset",
                };
                container.Add(create);
                return;
            }

            var path = AssetDatabase.GetAssetPath(asset);
            if (!DebugConsoleSettingsAsset.IsInResourcesFolder(path))
            {
                container.Add(new HelpBox(
                    $"The settings asset at '{path}' is not inside a Resources folder, so the console cannot load it at runtime. Move it into one, for example {DebugConsoleSettingsAsset.ResourcesFolder}.",
                    HelpBoxMessageType.Warning));
            }

            var serialized = new SerializedObject(asset);
            foreach (var field in s_fields)
            {
                container.Add(new PropertyField(serialized.FindProperty(field)));
            }

            var select = new Button(() =>
            {
                EditorGUIUtility.PingObject(asset);
                Selection.activeObject = asset;
            })
            {
                text = "Select settings asset",
            };
            container.Add(select);
            container.Bind(serialized);
        }
    }
}
