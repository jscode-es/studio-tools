using Studio.Runtime.Sound;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.SoundEvents
{
    /// <summary>The Audio Manager settings as a block of UI, for the Project Settings page.</summary>
    internal static class AudioSettingsPanel
    {
        internal static VisualElement Create()
        {
            var container = new VisualElement();
            Fill(container);
            return container;
        }

        private static void Fill(VisualElement container)
        {
            container.Clear();

            var asset = AudioSettingsAsset.Find();
            if (asset == null)
            {
                container.Add(new HelpBox(
                    "There is no settings asset, so the Audio Manager uses its defaults (32 voices, 1.5 s music crossfade, all buses at full volume, no mixer). Create one to change them.",
                    HelpBoxMessageType.Info));
                container.Add(new Button(() =>
                {
                    AudioSettingsAsset.FindOrCreate();
                    Fill(container);
                })
                {
                    text = "Create settings asset",
                });
                return;
            }

            var path = AssetDatabase.GetAssetPath(asset);
            if (!AudioSettingsAsset.IsInResourcesFolder(path))
            {
                container.Add(new HelpBox(
                    $"The settings asset at '{path}' is not inside a Resources folder, so the game cannot load it. Move it into one, for example {AudioSettingsAsset.ResourcesFolder}.",
                    HelpBoxMessageType.Warning));
            }

            var serialized = new SerializedObject(asset);
            container.Add(new PropertyField(serialized.FindProperty("_maxVoices"), "Max voices"));
            container.Add(new PropertyField(serialized.FindProperty("_musicFadeSeconds"), "Music crossfade (s)"));
            container.Add(new PropertyField(serialized.FindProperty("_buses"), "Buses"));
            container.Add(new Button(() =>
            {
                EditorGUIUtility.PingObject(asset);
                Selection.activeObject = asset;
            })
            {
                text = "Select settings asset",
            });
            container.Bind(serialized);
        }
    }
}
