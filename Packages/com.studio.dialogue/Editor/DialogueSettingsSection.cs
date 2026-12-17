using Studio.Editor.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Dialogue
{
    /// <summary>Adds the Dialogue and Quests settings to <b>Project Settings &gt; Studio</b>.</summary>
    public sealed class DialogueSettingsSection : IStudioSettingsSection
    {
        public string Id => "studio.dialogue.settings";

        public string Title => "Dialogue and Quests";

        public int Order => 450;

        public VisualElement CreateContent()
        {
            var serialized = new SerializedObject(DialogueEditorSettings.instance);
            var container = new VisualElement();

            container.Add(new PropertyField(serialized.FindProperty("_preflightEnabled"), "Check before a build"));

            container.Bind(serialized);
            container.TrackSerializedObjectValue(serialized, _ => DialogueEditorSettings.instance.SaveSettings());
            return container;
        }
    }
}
