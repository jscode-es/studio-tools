using System.Text;
using Studio.Runtime.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Studio.Editor.Modules.InteractionSystem
{
    /// <summary>Turns objects into interactables with sensible defaults for each kind.</summary>
    public static class InteractableFactory
    {
        public static string AddTo(GameObject target, InteractionKind kind)
        {
            if (target == null)
            {
                return "Select an object in the scene first.";
            }

            if (!target.scene.IsValid() || EditorUtility.IsPersistent(target))
            {
                return "Select an object inside an open scene.";
            }

            if (target.GetComponent<Interactable>() != null)
            {
                return "'" + target.name + "' is already an Interactable.";
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Add Interactable");
            var group = Undo.GetCurrentGroup();
            var notes = new StringBuilder("'" + target.name + "' is now a " + kind + ". ");

            var interactable = Undo.AddComponent<Interactable>(target);
            ApplyDefaults(interactable, kind);

            if (target.GetComponentInChildren<Collider>(true) == null)
            {
                Undo.AddComponent<BoxCollider>(target);
                notes.Append("It had no collider, so a box collider was added. ");
            }

            EditorSceneManager.MarkSceneDirty(target.scene);
            Undo.CollapseUndoOperations(group);
            return notes.ToString().TrimEnd();
        }

        private static void ApplyDefaults(Interactable interactable, InteractionKind kind)
        {
            var serialized = new SerializedObject(interactable);
            serialized.FindProperty("_kind").enumValueIndex = (int)kind;

            switch (kind)
            {
                case InteractionKind.Door:
                    serialized.FindProperty("_motionRotation").vector3Value = new Vector3(0f, 90f, 0f);
                    serialized.FindProperty("_motionDuration").floatValue = 0.8f;
                    break;
                case InteractionKind.Lever:
                    serialized.FindProperty("_motionRotation").vector3Value = new Vector3(60f, 0f, 0f);
                    serialized.FindProperty("_motionDuration").floatValue = 0.3f;
                    break;
                case InteractionKind.Pickup:
                    serialized.FindProperty("_destroyOnPickup").boolValue = false;
                    break;
                case InteractionKind.Talk:
                    serialized.FindProperty("_maxDistance").floatValue = 2.5f;
                    break;
            }

            serialized.ApplyModifiedProperties();
        }
    }
}
