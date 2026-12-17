using Studio.Editor.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Streaming
{
    /// <summary>Adds the World Streaming settings to <b>Project Settings &gt; Studio</b>.</summary>
    public sealed class StreamingSettingsSection : IStudioSettingsSection
    {
        public string Id => "studio.streaming.settings";

        public string Title => "World Streaming";

        public int Order => 440;

        public VisualElement CreateContent()
        {
            var serialized = new SerializedObject(StreamingEditorSettings.instance);
            var container = new VisualElement();

            container.Add(new PropertyField(serialized.FindProperty("_preflightEnabled"), "Check before a build"));
            container.Add(new PropertyField(serialized.FindProperty("_showGridInSceneView"), "Draw the cell grid in the Scene view"));
            container.Add(new PropertyField(serialized.FindProperty("_addCellsToBuild"), "Add new cell scenes to the Build Settings"));
            container.Add(new PropertyField(serialized.FindProperty("_enormousMegabytes"), "Report cells bigger than (MB)"));
            container.Add(new PropertyField(serialized.FindProperty("_crossingTolerance"), "Objects may stick out by (m)"));

            container.Bind(serialized);
            container.TrackSerializedObjectValue(serialized, _ =>
            {
                StreamingEditorSettings.instance.SaveSettings();
                SceneView.RepaintAll();
            });
            return container;
        }
    }
}
