using System.Text;
using Studio.Runtime.Items;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.InventorySystem
{
    /// <summary>Gets a player ready to carry things: the Inventory, the screen to see it and, when installed, saving.</summary>
    public static class InventorySetup
    {
        public readonly struct Result
        {
            public Result(bool succeeded, string message)
            {
                Succeeded = succeeded;
                Message = message;
            }

            public bool Succeeded { get; }

            public string Message { get; }
        }

        public static Result Apply(GameObject player, bool addView, bool addSaving)
        {
            if (player == null)
            {
                return new Result(false, "Select the player in the scene first.");
            }

            if (!player.scene.IsValid() || EditorUtility.IsPersistent(player))
            {
                return new Result(false, "Select the player inside an open scene. Prefab assets cannot be set up from here.");
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Set up Inventory");
            var group = Undo.GetCurrentGroup();
            var notes = new StringBuilder();

            var inventory = player.GetComponent<Inventory>();
            if (inventory == null)
            {
                inventory = Undo.AddComponent<Inventory>(player);
                notes.Append("Added the Inventory. ");
            }

            var database = InventoryAssets.EnsureDatabase();
            var serialized = new SerializedObject(inventory);
            serialized.FindProperty("_database").objectReferenceValue = database;
            serialized.FindProperty("_isMain").boolValue = true;
            serialized.ApplyModifiedProperties();

            if (addSaving)
            {
                notes.Append(EnsureSaving(player));
            }

            if (addView)
            {
                notes.Append(EnsureView(inventory));
            }

            EditorSceneManager.MarkSceneDirty(player.scene);
            Undo.CollapseUndoOperations(group);

            if (notes.Length == 0)
            {
                notes.Append("The player was already set up.");
            }

            return new Result(true, notes.ToString().TrimEnd());
        }

        private static string EnsureSaving(GameObject player)
        {
            var saveState = OptionalTypes.Find(OptionalTypes.SaveState);
            var saveable = OptionalTypes.Find(OptionalTypes.Saveable);
            if (saveState == null || saveable == null)
            {
                return string.Empty;
            }

            if (player.GetComponent(saveState) != null)
            {
                return string.Empty;
            }

            if (player.GetComponent(saveable) == null)
            {
                Undo.AddComponent(player, saveable);
            }

            Undo.AddComponent(player, saveState);
            return "Added saving (open Studio > Gameplay > Save System > Scene to give it an id). ";
        }

        private static string EnsureView(Inventory inventory)
        {
            var existing = Object.FindObjectsByType<InventoryView>(FindObjectsInactive.Include);
            if (existing.Length > 0)
            {
                var existingObject = new SerializedObject(existing[0]);
                var current = existingObject.FindProperty("_inventory");
                if (current.objectReferenceValue == null)
                {
                    current.objectReferenceValue = inventory;
                    existingObject.ApplyModifiedProperties();
                }

                return "The scene already has an inventory screen, it was kept. ";
            }

            var holder = new GameObject("Inventory View");
            Undo.RegisterCreatedObjectUndo(holder, "Add Inventory View");
            var document = Undo.AddComponent<UIDocument>(holder);
            var view = Undo.AddComponent<InventoryView>(holder);
            Undo.AddComponent<InventoryInput>(holder);

            var settings = InventoryAssets.EnsurePanelSettings();
            Undo.RecordObject(document, "Assign Panel Settings");
            document.panelSettings = settings;
            EditorUtility.SetDirty(document);

            var sheet = InventoryAssets.LoadUiKitSheet();
            var viewObject = new SerializedObject(view);
            viewObject.FindProperty("_inventory").objectReferenceValue = inventory;
            viewObject.FindProperty("_panelSettings").objectReferenceValue = settings;
            viewObject.FindProperty("_themeSheet").objectReferenceValue = sheet;
            viewObject.ApplyModifiedProperties();

            return "Added the inventory screen (Tab or I to open)" + (sheet != null ? " with the UI Kit look. " : ". ");
        }
    }
}
