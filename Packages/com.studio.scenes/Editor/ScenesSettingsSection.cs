using Studio.Editor.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.SceneLoading
{
    /// <summary>Adds the Scenes settings to <b>Project Settings &gt; Studio</b>.</summary>
    public sealed class ScenesSettingsSection : IStudioSettingsSection
    {
        public string Id => "studio.scenes.settings";

        public string Title => "Scenes";

        public int Order => 430;

        public VisualElement CreateContent()
        {
            var serialized = new SerializedObject(ScenesEditorSettings.instance);
            var container = new VisualElement();

            container.Add(new PropertyField(serialized.FindProperty("_playFromBootstrap"), "Play always starts the Bootstrap scene"));
            container.Add(new PropertyField(serialized.FindProperty("_preflightEnabled"), "Check before a build"));
            container.Add(new PropertyField(serialized.FindProperty("_reportUngroupedScenes"), "Mention scenes that no group uses"));

            container.Bind(serialized);
            container.TrackSerializedObjectValue(serialized, _ =>
            {
                ScenesEditorSettings.instance.SaveSettings();
                BootstrapPlayMode.Apply();
            });
            return container;
        }
    }
}
