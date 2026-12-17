using Studio.Editor.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>Adds the Physics settings to <b>Project Settings &gt; Studio</b>.</summary>
    public sealed class PhysicsSettingsSection : IStudioSettingsSection
    {
        public string Id => "studio.physics.settings";

        public string Title => "Physics";

        public int Order => 420;

        public VisualElement CreateContent()
        {
            var serialized = new SerializedObject(PhysicsSettings.instance);
            var container = new VisualElement();

            container.Add(new PropertyField(serialized.FindProperty("_layerPreset"), "Layer preset"));
            container.Add(new PropertyField(serialized.FindProperty("_minMass"), "Lightest Rigidbody"));
            container.Add(new PropertyField(serialized.FindProperty("_maxMass"), "Heaviest Rigidbody"));
            container.Add(new PropertyField(serialized.FindProperty("_reportTriggersWithoutBody"), "Mention triggers without a Rigidbody"));
            container.Add(new PropertyField(serialized.FindProperty("_preflightEnabled"), "Check before a build"));
            container.Add(new PropertyField(serialized.FindProperty("_preflightChecksLayerPreset"), "Warn when the layers differ from the preset"));

            container.Bind(serialized);
            container.TrackSerializedObjectValue(serialized, _ => PhysicsSettings.instance.SaveSettings());
            return container;
        }
    }
}
