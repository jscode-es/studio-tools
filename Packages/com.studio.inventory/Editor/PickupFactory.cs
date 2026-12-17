using Studio.Runtime.Items;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Studio.Editor.Modules.InventorySystem
{
    /// <summary>Turns scene objects into pickups of an item. Needs the Interaction System.</summary>
    public static class PickupFactory
    {
        private const int PickupKind = 2;

        public static bool IsAvailable => OptionalTypes.Find(OptionalTypes.Pickup) != null;

        public static string MakePickup(GameObject target, ItemDefinition item, int count)
        {
            var type = OptionalTypes.Find(OptionalTypes.Pickup);
            if (type == null)
            {
                return "Install the Interaction System from the Module Manager to make pickups.";
            }

            if (item == null)
            {
                return "Choose the item first.";
            }

            if (target == null)
            {
                return "Select an object in the scene first.";
            }

            if (!target.scene.IsValid() || EditorUtility.IsPersistent(target))
            {
                return "Select an object inside an open scene.";
            }

            if (target.GetComponent(type) != null)
            {
                return "'" + target.name + "' is already a pickup.";
            }

            if (target.GetComponent<Studio.Runtime.Items.Inventory>() != null)
            {
                return "'" + target.name + "' has an Inventory. A pickup goes on the object that lies in the world.";
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Make Pickup");
            var group = Undo.GetCurrentGroup();

            var pickup = Undo.AddComponent(target, type);
            var serialized = new SerializedObject(pickup);
            serialized.FindProperty("_item").objectReferenceValue = item;
            serialized.FindProperty("_count").intValue = Mathf.Max(1, count);
            serialized.FindProperty("_kind").enumValueIndex = PickupKind;
            serialized.FindProperty("_promptOverride").stringValue = "Pick up " + item.DisplayName;
            serialized.ApplyModifiedProperties();

            var note = string.Empty;
            if (target.GetComponentInChildren<Collider>(true) == null)
            {
                Undo.AddComponent<BoxCollider>(target);
                note = " It had no collider, so a box collider was added.";
            }

            EditorSceneManager.MarkSceneDirty(target.scene);
            Undo.CollapseUndoOperations(group);
            return "'" + target.name + "' now gives " + Mathf.Max(1, count) + " x " + item.DisplayName + "." + note;
        }
    }
}
