using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.AI.BehaviourTree;
using UnityEditor;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.BehaviourTree
{
    /// <summary>The checks of the Behaviour Tree Runner Inspector, as plain values so they can be tested.</summary>
    public static class BehaviourTreeRunnerChecks
    {
        public static void Evaluate(StudioInspectorReport report, bool hasTree, bool autoStart)
        {
            report
                .When(!hasTree && autoStart, StudioMessageSeverity.Warning, "No Tree is assigned, so this NPC does nothing. Assign a Behaviour Tree asset, or set Asset from code before the object is enabled.")
                .When(!hasTree && !autoStart, StudioMessageSeverity.Info, "No Tree is assigned yet. It must be set from code before StartTree() is called.")
                .When(hasTree && !autoStart, StudioMessageSeverity.Info, "Auto Start is off: the tree runs only after StartTree() is called.");
        }
    }

    [CustomEditor(typeof(BehaviourTreeRunner))]
    internal sealed class BehaviourTreeRunnerInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            return StudioInspector.Build(this, report =>
            {
                var tree = serializedObject.FindProperty("_tree");
                var autoStart = serializedObject.FindProperty("_autoStart");
                BehaviourTreeRunnerChecks.Evaluate(
                    report,
                    tree != null && tree.objectReferenceValue != null,
                    autoStart != null && autoStart.boolValue);
            });
        }
    }
}
