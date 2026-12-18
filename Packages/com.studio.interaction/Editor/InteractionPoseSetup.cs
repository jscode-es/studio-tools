using System.Text;
using Studio.Runtime.Interaction;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Studio.Editor.Modules.InteractionSystem
{
    /// <summary>
    /// Builds what poses need from the real Unity API: the component on the Animator, an example Animator Controller and a
    /// test room with one lever at each height. Nothing is shipped as a hand-written asset, so it always matches the Unity version.
    /// </summary>
    public static class InteractionPoseSetup
    {
        public const string ControllerFolder = "Assets/_Project/Animation";
        public const string ExampleControllerName = "InteractionExample.controller";

        private const string AddMenuPath = "GameObject/Studio/Interaction/Add Interaction Animator";
        private const string RoomMenuPath = "GameObject/Studio/Interaction/Create Pose Test Room";
        private const string RoomName = "Interaction Pose Test Room";

        private static readonly HeightBand[] Bands = { HeightBand.Low, HeightBand.Mid, HeightBand.High, HeightBand.Overhead };

        // Heights above the feet that fall in each band for the default 1.8 m body.
        private static readonly float[] BandHeights = { 0.25f, 1.0f, 1.7f, 2.2f };

        /// <summary>Puts an Interaction Animator on the Animator of the selected object (or its model).</summary>
        public static string AddAnimatorTo(GameObject target)
        {
            if (target == null)
            {
                return "Select the player in the scene first.";
            }

            if (!target.scene.IsValid() || EditorUtility.IsPersistent(target))
            {
                return "Select the player inside an open scene.";
            }

            var animator = target.GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                animator = target.GetComponentInParent<Animator>();
            }

            if (animator == null)
            {
                return "'" + target.name + "' has no Animator, neither on it nor on its children. Add the model with its Animator first.";
            }

            if (animator.GetComponent<InteractionAnimator>() != null)
            {
                return "'" + animator.name + "' already has an Interaction Animator.";
            }

            Undo.AddComponent<InteractionAnimator>(animator.gameObject);
            EditorSceneManager.MarkSceneDirty(animator.gameObject.scene);

            var message = new StringBuilder("Added the Interaction Animator to '" + animator.name + "'. ");
            if (animator.GetComponentInParent<Interactor>() == null)
            {
                message.Append("There is no Interactor on it or its parents yet: set the player up first. ");
            }

            if (animator.runtimeAnimatorController == null)
            {
                message.Append("The Animator has no Controller: use 'Create an example Animator Controller' in the Inspector.");
            }

            return message.ToString().TrimEnd();
        }

        /// <summary>
        /// Creates a controller with the trigger, the two integers and one state per height, and gives it to the Animator when it
        /// has none. The states have no clips: assign your own animations to them.
        /// </summary>
        public static AnimatorController CreateExampleController(GameObject animatorOwner)
        {
            InteractionAssets.EnsureFolder(ControllerFolder);
            var path = AssetDatabase.GenerateUniqueAssetPath(ControllerFolder + "/" + ExampleControllerName);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            if (controller == null)
            {
                return null;
            }

            controller.AddParameter(InteractionAnimator.DefaultTrigger, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(InteractionAnimator.DefaultBandParameter, AnimatorControllerParameterType.Int);
            controller.AddParameter(InteractionAnimator.DefaultSideParameter, AnimatorControllerParameterType.Int);

            var layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;

            var machine = controller.layers[0].stateMachine;
            var idle = machine.AddState("Idle");
            machine.defaultState = idle;

            for (var i = 0; i < Bands.Length; i++)
            {
                var state = machine.AddState(StateName(Bands[i]));

                var enter = machine.AddAnyStateTransition(state);
                enter.hasExitTime = false;
                enter.duration = 0.1f;
                enter.canTransitionToSelf = false;
                enter.AddCondition(AnimatorConditionMode.If, 0f, InteractionAnimator.DefaultTrigger);
                enter.AddCondition(AnimatorConditionMode.Equals, (float)(int)Bands[i], InteractionAnimator.DefaultBandParameter);

                var leave = state.AddTransition(idle);
                leave.hasExitTime = true;
                leave.exitTime = 0.9f;
                leave.duration = 0.1f;
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            if (animatorOwner != null)
            {
                var animator = animatorOwner.GetComponent<Animator>();
                if (animator != null && animator.runtimeAnimatorController == null)
                {
                    Undo.RecordObject(animator, "Assign Animator Controller");
                    animator.runtimeAnimatorController = controller;
                    EditorUtility.SetDirty(animator);
                }
            }

            return controller;
        }

        /// <summary>The name of the state the example controller uses for a height.</summary>
        public static string StateName(HeightBand band)
        {
            return "Interact " + band;
        }

        /// <summary>
        /// Builds a room in the open scene with a lever at each height band and a player set up with a pose, to try the whole
        /// thing without any animation clip: the lever moves when the grab happens, a moment after the press.
        /// </summary>
        public static string CreateTestRoom(GameObject existingPlayer)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return "Open a scene first.";
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Create Pose Test Room");
            var group = Undo.GetCurrentGroup();

            var room = new GameObject(RoomName);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(room.transform, false);
            floor.transform.localScale = new Vector3(14f, 0.1f, 8f);
            floor.transform.localPosition = new Vector3(0f, -0.05f, 0f);

            for (var i = 0; i < Bands.Length; i++)
            {
                BuildStation(room.transform, Bands[i], BandHeights[i], new Vector3(-4.5f + 3f * i, 0f, 1.5f));
            }

            var usable = existingPlayer != null
                         && existingPlayer.scene.IsValid()
                         && !EditorUtility.IsPersistent(existingPlayer)
                         && existingPlayer.GetComponentInChildren<Interactor>(true) != null;
            var player = usable ? existingPlayer : BuildPlayer(room.transform);

            var setup = PlayerSetup.Apply(player, DetectionMode.Proximity, true);
            var poseNote = AddAnimatorTo(player);

            Undo.RegisterCreatedObjectUndo(room, "Create Pose Test Room");
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = player;

            return "Created '" + RoomName + "' with a lever at each height. " + setup.Message + " " + poseNote
                   + " Press Play and move the player next to a lever (drag it in the Scene view or use your own controller).";
        }

        private static void BuildStation(Transform parent, HeightBand band, float height, Vector3 position)
        {
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Lever " + band;
            post.transform.SetParent(parent, false);
            var postHeight = height + 0.15f;
            post.transform.localScale = new Vector3(0.2f, postHeight, 0.2f);
            post.transform.localPosition = position + new Vector3(0f, postHeight * 0.5f, 0f);

            // The handle is a sibling, not a child: the post is stretched, and a child would be stretched with it.
            var handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            handle.name = "Handle " + band;
            handle.transform.SetParent(parent, false);
            handle.transform.localPosition = position + new Vector3(0f, height, -0.2f);
            handle.transform.localScale = new Vector3(0.3f, 0.12f, 0.4f);
            Object.DestroyImmediate(handle.GetComponent<Collider>());

            InteractableFactory.AddTo(post, InteractionKind.Lever);
            var interactable = post.GetComponent<Interactable>();
            if (interactable == null)
            {
                return;
            }

            var serialized = new SerializedObject(interactable);
            serialized.FindProperty("_motionTarget").objectReferenceValue = handle.transform;
            serialized.ApplyModifiedProperties();

            var point = InteractionPointFactory.AddTo(interactable);
            if (point == null)
            {
                return;
            }

            point.transform.position = handle.transform.position;
            point.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            var pointObject = new SerializedObject(point);
            pointObject.FindProperty("_label").stringValue = band + " lever";
            pointObject.ApplyModifiedProperties();
        }

        private static GameObject BuildPlayer(Transform parent)
        {
            // The origin of the player is at its feet, like the Interactor expects.
            var player = new GameObject("Test Player");
            player.transform.SetParent(parent, false);
            player.transform.localPosition = new Vector3(0f, 0f, -1.5f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(player.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
            Object.DestroyImmediate(body.GetComponent<Collider>());

            var animator = player.AddComponent<Animator>();
            animator.applyRootMotion = false;
            CreateExampleController(player);
            return player;
        }

        [MenuItem(AddMenuPath, false, 31)]
        private static void AddFromMenu()
        {
            var message = AddAnimatorTo(Selection.activeGameObject);
            Debug.Log("[Studio Interaction] " + message);
        }

        [MenuItem(AddMenuPath, true)]
        private static bool ValidateAddFromMenu()
        {
            var selected = Selection.activeGameObject;
            return selected != null && !EditorUtility.IsPersistent(selected);
        }

        [MenuItem(RoomMenuPath, false, 32)]
        private static void CreateRoomFromMenu()
        {
            Debug.Log("[Studio Interaction] " + CreateTestRoom(Selection.activeGameObject));
        }
    }
}
