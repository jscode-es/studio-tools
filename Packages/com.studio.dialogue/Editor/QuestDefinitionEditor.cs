using Studio.Runtime.Dialogue;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Dialogue
{
    /// <summary>The Inspector of a quest: its fields, and what is wrong with it.</summary>
    [CustomEditor(typeof(QuestDefinition))]
    public sealed class QuestDefinitionEditor : UnityEditor.Editor
    {
        private VisualElement _issues;

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            _issues = new VisualElement();
            root.Add(_issues);

            var iterator = serializedObject.GetIterator();
            var enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (iterator.propertyPath == "m_Script")
                {
                    continue;
                }

                root.Add(new PropertyField(iterator.Copy()));
            }

            root.Bind(serializedObject);
            root.TrackSerializedObjectValue(serializedObject, _ => Refresh());
            Refresh();
            return root;
        }

        private void Refresh()
        {
            var quest = target as QuestDefinition;
            if (quest == null)
            {
                return;
            }

            _issues.Clear();
            var report = DialogueValidator.AnalyzeOne(quest, DialogueProject.KnownItemIds());
            for (var i = 0; i < report.Findings.Count; i++)
            {
                var finding = report.Findings[i];
                var text = finding.Location.Length > 0 ? finding.Location + ": " + finding.Message : finding.Message;
                _issues.Add(new HelpBox(text, DialogueGraphEditor.ToMessageType(finding.Severity)));
            }
        }
    }
}
