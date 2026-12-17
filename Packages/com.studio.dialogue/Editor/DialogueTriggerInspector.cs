using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.Dialogue;
using UnityEditor;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Dialogue
{
    /// <summary>The checks of the Dialogue Trigger Inspector, as plain values so they can be tested.</summary>
    public static class DialogueTriggerChecks
    {
        public static void Evaluate(StudioInspectorReport report, bool hasDialogue, bool hasId, bool hasRunner)
        {
            report
                .When(!hasDialogue && !hasId, StudioMessageSeverity.Error, "Nothing to play: assign a Dialogue, or type the id of a dialogue in the database.")
                .When(!hasDialogue && hasId, StudioMessageSeverity.Info, "The dialogue is looked up by id in the Dialogue Database when it plays. A wrong id plays nothing.")
                .When(!hasRunner, StudioMessageSeverity.Warning, "There is no Dialogue Runner in the scene, so this trigger cannot start a conversation. Add one from Studio > Gameplay > Dialogue and Quests.");
        }
    }

    [CustomEditor(typeof(DialogueTrigger))]
    internal sealed class DialogueTriggerInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            return StudioInspector.Build(this, report =>
            {
                var dialogue = serializedObject.FindProperty("_dialogue");
                var id = serializedObject.FindProperty("_dialogueId");
                var hasRunner = UnityEngine.Object.FindFirstObjectByType<DialogueRunner>(UnityEngine.FindObjectsInactive.Include) != null;
                DialogueTriggerChecks.Evaluate(
                    report,
                    dialogue != null && dialogue.objectReferenceValue != null,
                    id != null && !string.IsNullOrWhiteSpace(id.stringValue),
                    hasRunner);
            });
        }
    }
}
