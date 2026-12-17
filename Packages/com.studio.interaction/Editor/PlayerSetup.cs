using System.Text;
using Studio.Runtime.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.InteractionSystem
{
    /// <summary>Gets a player ready to use things: the Interactor, the button, and the prompt on screen.</summary>
    public static class PlayerSetup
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

        public static Result Apply(GameObject player, DetectionMode mode, bool addPrompt)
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
            Undo.SetCurrentGroupName("Set up Interaction");
            var group = Undo.GetCurrentGroup();
            var notes = new StringBuilder();

            var interactor = player.GetComponent<Interactor>();
            if (interactor == null)
            {
                interactor = Undo.AddComponent<Interactor>(player);
                notes.Append("Added the Interactor. ");
            }

            ConfigureInteractor(interactor, mode, player);

            if (player.GetComponentInChildren<IInteractionInput>() == null)
            {
                Undo.AddComponent<StudioInteractionInput>(player);
                notes.Append("Added the input (E / gamepad X). ");
            }

            if (addPrompt)
            {
                notes.Append(EnsurePrompt(interactor));
            }

            EditorSceneManager.MarkSceneDirty(player.scene);
            Undo.CollapseUndoOperations(group);

            if (notes.Length == 0)
            {
                notes.Append("The player was already set up. Its detection mode was updated.");
            }

            return new Result(true, notes.ToString().TrimEnd());
        }

        private static void ConfigureInteractor(Interactor interactor, DetectionMode mode, GameObject player)
        {
            var serialized = new SerializedObject(interactor);
            serialized.FindProperty("_mode").enumValueIndex = (int)mode;

            var origin = serialized.FindProperty("_origin");
            if (mode == DetectionMode.Look)
            {
                var camera = Camera.main;
                if (camera == null)
                {
                    camera = player.GetComponentInChildren<Camera>();
                }

                origin.objectReferenceValue = camera != null ? camera.transform : null;
            }
            else
            {
                origin.objectReferenceValue = null;
            }

            serialized.ApplyModifiedProperties();
        }

        private static string EnsurePrompt(Interactor interactor)
        {
            var existing = UnityEngine.Object.FindObjectsByType<InteractionPromptView>(FindObjectsInactive.Include);
            if (existing.Length > 0)
            {
                var serializedExisting = new SerializedObject(existing[0]);
                var current = serializedExisting.FindProperty("_interactor");
                if (current.objectReferenceValue == null)
                {
                    current.objectReferenceValue = interactor;
                    serializedExisting.ApplyModifiedProperties();
                }

                return "The scene already has a prompt, it was kept. ";
            }

            var holder = new GameObject("Interaction Prompt");
            Undo.RegisterCreatedObjectUndo(holder, "Add Interaction Prompt");
            var document = Undo.AddComponent<UIDocument>(holder);
            var view = Undo.AddComponent<InteractionPromptView>(holder);

            var settings = InteractionAssets.EnsurePanelSettings();
            Undo.RecordObject(document, "Assign Panel Settings");
            document.panelSettings = settings;
            EditorUtility.SetDirty(document);

            var viewObject = new SerializedObject(view);
            viewObject.FindProperty("_interactor").objectReferenceValue = interactor;
            viewObject.FindProperty("_panelSettings").objectReferenceValue = settings;
            viewObject.FindProperty("_themeSheet").objectReferenceValue = InteractionAssets.LoadUiKitSheet();
            viewObject.FindProperty("_placement").enumValueIndex = (int)PromptPlacement.World;
            viewObject.ApplyModifiedProperties();

            return "Added the prompt on screen" + (InteractionAssets.LoadUiKitSheet() != null ? " with the UI Kit look. " : ". ");
        }
    }
}
