using Studio.Runtime.LevelDesign;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Puts new blockout pieces in the scene, snapped to the grid, with Undo support.</summary>
    public static class BlockoutPlacer
    {
        /// <summary>Rounds a value to the nearest multiple of the grid size.</summary>
        public static float Snap(float value, float grid)
        {
            return grid <= 0f ? value : Mathf.Round(value / grid) * grid;
        }

        public static Vector3 Snap(Vector3 value, float grid)
        {
            return new Vector3(Snap(value.x, grid), Snap(value.y, grid), Snap(value.z, grid));
        }

        /// <summary>Creates a piece at the centre of the scene view (or the origin without one) and selects it.</summary>
        public static BlockoutPiece Place(BlockoutPreset preset)
        {
            var sceneView = SceneView.lastActiveSceneView;
            var target = sceneView != null ? sceneView.pivot : Vector3.zero;
            return PlaceAt(preset, Snap(target, BlockoutSettings.instance.GridSize));
        }

        public static BlockoutPiece PlaceAt(BlockoutPreset preset, Vector3 position)
        {
            var gameObject = new GameObject(preset.Name);
            Undo.RegisterCreatedObjectUndo(gameObject, "Place blockout piece");
            gameObject.transform.SetParent(GetOrCreateRoot().transform, false);
            gameObject.transform.position = position;

            var piece = Undo.AddComponent<BlockoutPiece>(gameObject);
            piece.Role = preset.Role;
            piece.SetSteps(preset.Steps);
            piece.SetOpening(preset.OpeningWidth, preset.OpeningHeight, preset.OpeningSill);
            piece.Configure(preset.Shape, preset.Size);

            // New pieces come out in the working colour; the base grey is followed, not stored.
            var working = BlockoutColorState.Current;
            if (!BlockoutColorState.IsBase(working))
            {
                piece.SetCustomColor(working);
            }

            BlockoutStyler.Apply(piece);

            Selection.activeGameObject = gameObject;
            return piece;
        }

        /// <summary>The scene object that groups every placed piece. Created on first use.</summary>
        public static GameObject GetOrCreateRoot()
        {
            var name = BlockoutSettings.instance.RootName;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }
            }

            var created = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(created, "Create blockout root");
            return created;
        }
    }
}
