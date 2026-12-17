using Studio.Runtime.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Studio.Editor.Modules.InteractionSystem
{
    /// <summary>Adds an <see cref="InteractionPoint"/> to an interactable, placed on the object and ready to be moved to the handle.</summary>
    public static class InteractionPointFactory
    {
        private const string MenuPath = "GameObject/Studio/Interaction/Add Interaction Point";

        /// <summary>Creates the point as a child of the interactable. Returns null when it cannot be added.</summary>
        public static InteractionPoint AddTo(Interactable interactable)
        {
            if (interactable == null)
            {
                return null;
            }

            var owner = interactable.gameObject;
            if (EditorUtility.IsPersistent(owner))
            {
                return null;
            }

            var holder = new GameObject("Interaction Point");
            Undo.RegisterCreatedObjectUndo(holder, "Add Interaction Point");
            GameObjectUtility.SetParentAndAlign(holder, owner);

            holder.transform.position = interactable.TryGetBounds(out var bounds) ? bounds.center : owner.transform.position;
            holder.transform.rotation = owner.transform.rotation;

            var point = Undo.AddComponent<InteractionPoint>(holder);
            if (owner.scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(owner.scene);
            }

            Selection.activeGameObject = holder;
            return point;
        }

        [MenuItem(MenuPath, false, 30)]
        private static void AddFromMenu()
        {
            var selected = Selection.activeGameObject;
            var interactable = selected != null ? selected.GetComponentInParent<Interactable>() : null;
            AddTo(interactable);
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateAddFromMenu()
        {
            var selected = Selection.activeGameObject;
            return selected != null && !EditorUtility.IsPersistent(selected) && selected.GetComponentInParent<Interactable>() != null;
        }
    }
}
