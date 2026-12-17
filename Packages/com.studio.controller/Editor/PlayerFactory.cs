using Studio.Runtime.Controller;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Studio.Editor.Modules.PlayerControl
{
    /// <summary>
    /// Builds a complete player in the open scene: body, input, controller, model and camera. The whole thing is one
    /// Undo step, and an existing main camera is reused instead of adding a second one.
    /// </summary>
    public static class PlayerFactory
    {
        public const string PlayerName = "Player";

        /// <summary>A problem with an optional part of the last player created (for example Cinemachine). Null when all went well.</summary>
        public static string LastWarning { get; private set; }

        /// <summary>Creates the player with the camera of Studio. Returns null and fills <paramref name="error"/> when it cannot.</summary>
        public static PlayerController Create(ControllerProfile profile, GameObject visualPrefab, Vector3 position, out string error)
        {
            return Create(profile, visualPrefab, position, false, out error);
        }

        /// <summary>
        /// Creates the player. With <paramref name="useCinemachine"/> the camera is placed by Cinemachine when it is
        /// installed; otherwise the player keeps the camera of Studio and <see cref="LastWarning"/> says why.
        /// </summary>
        public static PlayerController Create(ControllerProfile profile, GameObject visualPrefab, Vector3 position, bool useCinemachine, out string error)
        {
            error = null;
            LastWarning = null;
            if (profile == null)
            {
                error = "Choose a profile first.";
                return null;
            }

            if (visualPrefab != null && !EditorUtility.IsPersistent(visualPrefab))
            {
                error = "The model must be a prefab or a model asset from the Project window, not a scene object.";
                return null;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Create player");
            var group = Undo.GetCurrentGroup();

            var capsule = profile.Capsule.Clamped();
            var root = new GameObject(PlayerName);
            Undo.RegisterCreatedObjectUndo(root, "Create player");
            root.transform.position = position;

            var body = Undo.AddComponent<CharacterController>(root);
            body.radius = capsule.Radius;
            body.height = capsule.Height;
            body.center = new Vector3(0f, capsule.Height * 0.5f, 0f);
            body.stepOffset = capsule.StepHeight;
            body.skinWidth = capsule.SkinWidth;
            body.slopeLimit = Mathf.Clamp(profile.Movement.MaxSlopeAngle, 0f, 89f);

            Undo.AddComponent<StudioPlayerInput>(root);
            var controller = Undo.AddComponent<PlayerController>(root);

            var visual = BuildVisual(root.transform, profile, capsule, visualPrefab);
            var playerCamera = BuildCamera();

            Undo.RecordObject(controller, "Configure player");
            controller.Configure(profile, playerCamera, visual);
            EditorUtility.SetDirty(controller);

            Undo.RecordObject(playerCamera, "Configure player camera");
            playerCamera.Configure(controller, profile);
            EditorUtility.SetDirty(playerCamera);

            if (useCinemachine && !CinemachineBridge.TryBuild(controller, playerCamera, profile, out var cinemachineError))
            {
                LastWarning = cinemachineError;
            }

            Selection.activeGameObject = root;
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(root.scene);
            return controller;
        }

        private static Transform BuildVisual(Transform parent, ControllerProfile profile, CapsuleSettings capsule, GameObject visualPrefab)
        {
            if (visualPrefab != null)
            {
                var instance = PrefabUtility.InstantiatePrefab(visualPrefab, parent) as GameObject;
                if (instance == null)
                {
                    return null;
                }

                Undo.RegisterCreatedObjectUndo(instance, "Create player model");
                instance.name = "Visual";
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;

                // The physics belong to the CharacterController; colliders on the model would fight it.
                foreach (var collider in instance.GetComponentsInChildren<Collider>())
                {
                    Undo.RecordObject(collider, "Disable model collider");
                    collider.enabled = false;
                }

                return instance.transform;
            }

            if (profile.Kind == PlayerKind.FirstPerson)
            {
                return null;
            }

            var placeholder = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Undo.RegisterCreatedObjectUndo(placeholder, "Create player placeholder");
            placeholder.name = "Visual";
            placeholder.transform.SetParent(parent, false);
            placeholder.transform.localPosition = new Vector3(0f, capsule.Height * 0.5f, 0f);
            placeholder.transform.localScale = new Vector3(capsule.Radius * 2f, capsule.Height * 0.5f, capsule.Radius * 2f);

            var primitiveCollider = placeholder.GetComponent<Collider>();
            if (primitiveCollider != null)
            {
                Object.DestroyImmediate(primitiveCollider);
            }

            return placeholder.transform;
        }

        private static PlayerCamera BuildCamera()
        {
            var main = Camera.main;
            if (main != null)
            {
                var existing = main.GetComponent<PlayerCamera>();
                return existing != null ? existing : Undo.AddComponent<PlayerCamera>(main.gameObject);
            }

            var go = new GameObject("Player Camera");
            Undo.RegisterCreatedObjectUndo(go, "Create player camera");
            go.tag = "MainCamera";
            Undo.AddComponent<Camera>(go);
            Undo.AddComponent<AudioListener>(go);
            return Undo.AddComponent<PlayerCamera>(go);
        }
    }
}
