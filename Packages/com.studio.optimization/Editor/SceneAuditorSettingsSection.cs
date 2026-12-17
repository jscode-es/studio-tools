using Studio.Editor.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.SceneAuditor
{
    /// <summary>Adds the Scene Auditor settings to <b>Project Settings &gt; Studio</b>.</summary>
    public sealed class SceneAuditorSettingsSection : IStudioSettingsSection
    {
        public string Id => "studio.optimization.sceneauditor";

        public string Title => "Scene Auditor";

        public int Order => 400;

        public VisualElement CreateContent()
        {
            var serialized = new SerializedObject(SceneAuditorSettings.instance);
            var container = new VisualElement();

            container.Add(new PropertyField(serialized.FindProperty("_platforms"), "Platform budgets"));
            container.Add(new PropertyField(serialized.FindProperty("_defaultPlatform"), "Default platform"));
            container.Add(new PropertyField(serialized.FindProperty("_warningRatio"), "Warning at"));
            container.Add(new PropertyField(serialized.FindProperty("_topCount"), "Most expensive objects shown"));
            container.Add(new PropertyField(serialized.FindProperty("_lodTriangleThreshold"), "Suggest LODs from (triangles)"));
            container.Add(new PropertyField(serialized.FindProperty("_simpleColliderMaxTriangles"), "Simple mesh collider up to (triangles)"));
            container.Add(new PropertyField(serialized.FindProperty("_heavyColliderTriangles"), "Heavy mesh collider from (triangles)"));
            container.Add(new PropertyField(serialized.FindProperty("_preflightEnabled"), "Audit before a build"));
            container.Add(new PropertyField(serialized.FindProperty("_blockBuildWhenOverBudget"), "Stop the build when over budget"));

            container.Bind(serialized);
            container.TrackSerializedObjectValue(serialized, _ => SceneAuditorSettings.instance.SaveSettings());
            return container;
        }
    }
}
