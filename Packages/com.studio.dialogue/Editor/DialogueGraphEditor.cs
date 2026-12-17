using Studio.Runtime.Dialogue;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Dialogue
{
    /// <summary>
    /// The Inspector of a dialogue: what is wrong with it, buttons to add nodes with a free id, the nodes themselves and
    /// a text outline of the conversation.
    /// </summary>
    [CustomEditor(typeof(DialogueGraph))]
    public sealed class DialogueGraphEditor : UnityEditor.Editor
    {
        private VisualElement _issues;
        private Label _outline;

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            _issues = new VisualElement();
            root.Add(_issues);

            root.Add(new PropertyField(serializedObject.FindProperty("_id")));
            root.Add(new PropertyField(serializedObject.FindProperty("_title")));
            root.Add(new PropertyField(serializedObject.FindProperty("_startNodeId")));
            root.Add(new PropertyField(serializedObject.FindProperty("_localizationTable")));

            var bar = new VisualElement { style = { flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap, marginTop = 6 } };
            AddNodeButton(bar, "Add line", DialogueNodeType.Line);
            AddNodeButton(bar, "Add choice", DialogueNodeType.Choice);
            AddNodeButton(bar, "Add branch", DialogueNodeType.Branch);
            AddNodeButton(bar, "Add action", DialogueNodeType.Action);
            AddNodeButton(bar, "Add end", DialogueNodeType.End);
            root.Add(bar);

            root.Add(new PropertyField(serializedObject.FindProperty("_nodes")));

            var foldout = new Foldout { text = "Outline", value = true };
            _outline = new Label { style = { whiteSpace = WhiteSpace.Normal } };
            _outline.selection.isSelectable = true;
            foldout.Add(_outline);
            root.Add(foldout);

            root.Bind(serializedObject);
            root.TrackSerializedObjectValue(serializedObject, _ => Refresh());
            Refresh();
            return root;
        }

        private void AddNodeButton(VisualElement bar, string label, DialogueNodeType type)
        {
            var button = new Button(() => AddNode(type)) { text = label };
            button.style.marginRight = 4;
            bar.Add(button);
        }

        private void AddNode(DialogueNodeType type)
        {
            var graph = (DialogueGraph)target;
            serializedObject.Update();
            var nodes = serializedObject.FindProperty("_nodes");
            nodes.arraySize++;
            var element = nodes.GetArrayElementAtIndex(nodes.arraySize - 1);

            // A new array element copies the one before it, so every field is set again.
            var id = FreeId(graph, type);
            element.FindPropertyRelative("_id").stringValue = id;
            element.FindPropertyRelative("_type").enumValueIndex = (int)type;
            element.FindPropertyRelative("_speaker").stringValue = string.Empty;
            element.FindPropertyRelative("_text").stringValue = string.Empty;
            element.FindPropertyRelative("_textKey").stringValue = string.Empty;
            element.FindPropertyRelative("_next").stringValue = string.Empty;
            element.FindPropertyRelative("_elseNext").stringValue = string.Empty;
            element.FindPropertyRelative("_conditions").arraySize = 0;
            element.FindPropertyRelative("_actions").arraySize = 0;
            element.FindPropertyRelative("_choices").arraySize = 0;

            var start = serializedObject.FindProperty("_startNodeId");
            if (string.IsNullOrEmpty(start.stringValue))
            {
                start.stringValue = id;
            }

            serializedObject.ApplyModifiedProperties();
            Refresh();
        }

        private static string FreeId(DialogueGraph graph, DialogueNodeType type)
        {
            var prefix = type.ToString().ToLowerInvariant();
            for (var i = 1; i < 10000; i++)
            {
                var candidate = prefix + "-" + i;
                if (!graph.TryGetNode(candidate, out _))
                {
                    return candidate;
                }
            }

            return prefix + "-" + graph.Nodes.Count;
        }

        private void Refresh()
        {
            var graph = target as DialogueGraph;
            if (graph == null)
            {
                return;
            }

            _issues.Clear();
            var report = DialogueValidator.AnalyzeOne(graph, DialogueProject.FindQuests(), DialogueProject.KnownItemIds());
            for (var i = 0; i < report.Findings.Count; i++)
            {
                var finding = report.Findings[i];
                var text = finding.Location.Length > 0 ? finding.Location + ": " + finding.Message : finding.Message;
                _issues.Add(new HelpBox(text, ToMessageType(finding.Severity)));
            }

            _outline.text = DialogueOutline.Build(graph);
        }

        internal static HelpBoxMessageType ToMessageType(DialogueSeverity severity)
        {
            switch (severity)
            {
                case DialogueSeverity.Error:
                    return HelpBoxMessageType.Error;
                case DialogueSeverity.Warning:
                    return HelpBoxMessageType.Warning;
                default:
                    return HelpBoxMessageType.Info;
            }
        }
    }
}
