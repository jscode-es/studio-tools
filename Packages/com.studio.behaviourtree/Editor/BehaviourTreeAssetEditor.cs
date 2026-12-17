using Studio.Runtime.AI.BehaviourTree;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.BehaviourTree
{
    /// <summary>The inspector of a tree asset: a short summary and a button to open the visual editor.</summary>
    [CustomEditor(typeof(BehaviourTreeAsset))]
    public sealed class BehaviourTreeAssetEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var tree = (BehaviourTreeAsset)target;
            var root = new VisualElement();

            var open = new Button(() => BehaviourTreeWindow.Open(tree)) { text = "Open in the Behaviour Tree editor" };
            open.style.height = 28;
            open.style.marginBottom = 6;
            root.Add(open);

            var summary = new Label($"{tree.Nodes.Count} nodes, {tree.BlackboardEntries.Count} blackboard values.");
            summary.style.opacity = 0.7f;
            root.Add(summary);
            return root;
        }
    }
}
