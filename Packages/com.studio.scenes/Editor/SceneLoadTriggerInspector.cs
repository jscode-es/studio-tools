using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.SceneLoading;
using UnityEditor;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.SceneLoading
{
    /// <summary>The checks of the Scene Load Trigger Inspector, as plain values so they can be tested.</summary>
    public static class SceneLoadTriggerChecks
    {
        public static void Evaluate(StudioInspectorReport report, bool hasGroup)
        {
            report.When(
                !hasGroup,
                StudioMessageSeverity.Info,
                "No Group is assigned, so Load Group does nothing. Load (text) and Reload still work, for example from a UnityEvent.");
        }
    }

    [CustomEditor(typeof(SceneLoadTrigger))]
    internal sealed class SceneLoadTriggerInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            return StudioInspector.Build(this, report =>
            {
                var group = serializedObject.FindProperty("_group");
                SceneLoadTriggerChecks.Evaluate(report, group != null && group.objectReferenceValue != null);
            });
        }
    }
}
