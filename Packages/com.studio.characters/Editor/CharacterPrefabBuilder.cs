using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Studio.Editor.Modules.CharacterSetup
{
    public enum CharacterRole
    {
        Player,
        Npc,
    }

    public enum BodyKind
    {
        CharacterController,
        CapsuleCollider,
    }

    /// <summary>What the final prefab of a character contains.</summary>
    public sealed class PrefabOptions
    {
        public string Name = "Character";
        public CharacterRole Role = CharacterRole.Player;
        public BodyKind Body = BodyKind.CharacterController;
        public bool AddBehaviourTree = true;
    }

    /// <summary>
    /// Builds the prefab of a character: the model with its Animator, a body (CharacterController or capsule) and, for
    /// an NPC, a NavMeshAgent and a Behaviour Tree Runner. A player prefab also gets the driver that links its
    /// animations to a Character Controller player when that package is installed.
    /// </summary>
    public static class CharacterPrefabBuilder
    {
        public const string FolderPath = "Assets/_Project/Prefabs/Characters";

        /// <summary>Creates the prefab and returns it. Returns null and fills <paramref name="error"/> when it cannot.</summary>
        public static GameObject Build(
            GameObject modelAsset,
            RuntimeAnimatorController controller,
            PrefabOptions options,
            List<string> notes,
            out string error)
        {
            error = null;
            if (modelAsset == null || !EditorUtility.IsPersistent(modelAsset))
            {
                error = "Choose a model from the Project window.";
                return null;
            }

            var modelPath = AssetDatabase.GetAssetPath(modelAsset);

            // Built in a private scene, so the open scene is neither changed nor marked as modified.
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject(options.Name);
                SceneManager.MoveGameObjectToScene(root, scene);

                var model = PrefabUtility.InstantiatePrefab(modelAsset, scene) as GameObject;
                if (model == null)
                {
                    error = "The model could not be instantiated.";
                    return null;
                }

                model.name = "Model";
                model.transform.SetParent(root.transform, false);

                SetUpAnimator(model, modelPath, controller, notes);

                var height = ModelMeasure.HeightOf(model);
                if (height <= 0f)
                {
                    notes.Add("The model has no renderer, so the capsule uses a default height of 1.8 m.");
                }

                var body = CharacterBodyFit.Fit(height);
                AddBody(root, options, body, notes);

                if (options.Role == CharacterRole.Player)
                {
                    if (!OptionalTypes.TryAdd(model, OptionalTypes.PlayerAnimatorDriver))
                    {
                        notes.Add("Character Controller is not installed, so the animations are not linked to a player. Install it and add Player Animator Driver to the Model.");
                    }
                }

                EnsureFolder(FolderPath);
                var path = AssetDatabase.GenerateUniqueAssetPath($"{FolderPath}/{options.Name}.prefab");
                var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                if (saved == null)
                {
                    error = "The prefab could not be saved.";
                    return null;
                }

                notes.Add($"Prefab saved at {path}.");
                return saved;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void SetUpAnimator(GameObject model, string modelPath, RuntimeAnimatorController controller, List<string> notes)
        {
            var animator = model.GetComponent<Animator>();
            if (animator == null)
            {
                animator = model.AddComponent<Animator>();
            }

            if (animator.avatar == null)
            {
                var avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
                if (avatar != null)
                {
                    animator.avatar = avatar;
                }
                else
                {
                    notes.Add("The model has no avatar. Apply the import rules first.");
                }
            }

            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            if (controller == null)
            {
                notes.Add("No Animator Controller was given: the character will not animate.");
            }
        }

        private static void AddBody(GameObject root, PrefabOptions options, CharacterBody body, List<string> notes)
        {
            if (options.Role == CharacterRole.Npc)
            {
                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.height = body.Height;
                capsule.radius = body.Radius;
                capsule.center = body.Center;

                var agent = root.AddComponent<NavMeshAgent>();
                agent.height = body.Height;
                agent.radius = body.Radius;

                if (options.AddBehaviourTree && !OptionalTypes.TryAdd(root, OptionalTypes.BehaviourTreeRunner))
                {
                    notes.Add("Behaviour Tree is not installed, so no Behaviour Tree Runner was added.");
                }

                return;
            }

            if (options.Body == BodyKind.CapsuleCollider)
            {
                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.height = body.Height;
                capsule.radius = body.Radius;
                capsule.center = body.Center;
                return;
            }

            var controller = root.AddComponent<CharacterController>();
            controller.height = body.Height;
            controller.radius = body.Radius;
            controller.center = body.Center;
            controller.stepOffset = body.StepHeight;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return;
            }

            var parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(parent))
            {
                return;
            }

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(assetPath));
        }
    }
}
