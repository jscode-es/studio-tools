using Studio.Runtime.LevelDesign;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>The outcome of swapping a blockout piece for art, or of undoing the swap.</summary>
    public readonly struct BlockoutReplaceResult
    {
        public BlockoutReplaceResult(bool success, string message, GameObject result)
        {
            Success = success;
            Message = message;
            Result = result;
        }

        public bool Success { get; }

        public string Message { get; }

        /// <summary>The art instance after a replace, or the restored piece after a revert.</summary>
        public GameObject Result { get; }
    }

    /// <summary>
    /// Swaps greybox pieces for final art keeping their position and rotation. The piece stays in the scene,
    /// deactivated, so the swap can be reverted.
    /// </summary>
    public static class BlockoutReplacer
    {
        public static BlockoutReplaceResult Replace(BlockoutPiece piece, GameObject prefab, BlockoutFitMode mode, bool alignToBase)
        {
            if (piece == null)
            {
                return Fail("There is no blockout piece to replace.");
            }

            if (prefab == null)
            {
                return Fail("Choose the art prefab first.");
            }

            if (!PrefabUtility.IsPartOfPrefabAsset(prefab))
            {
                return Fail($"'{prefab.name}' is not a prefab asset. Pick one from the Project window.");
            }

            var group = Undo.GetCurrentGroup();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, piece.transform.parent);
            Undo.RegisterCreatedObjectUndo(instance, "Replace blockout piece");

            // Measure the art at identity so its bounds do not depend on where the prefab happens to be.
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            instance.transform.localScale = Vector3.one;
            if (!TryMeasure(instance, out var bounds))
            {
                Undo.DestroyObjectImmediate(instance);
                Undo.CollapseUndoOperations(group);
                return Fail($"'{prefab.name}' has no renderers, so it cannot be fitted to the piece.");
            }

            var scale = BlockoutFit.Scale(mode, piece.WorldSize, bounds.size);
            instance.transform.localScale = scale;
            instance.transform.rotation = piece.transform.rotation;

            var position = piece.transform.position;
            if (alignToBase)
            {
                // The piece pivots at the centre of its base; put the art's base centre on it.
                var baseCentre = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                position -= piece.transform.rotation * Vector3.Scale(baseCentre, scale);
            }

            instance.transform.position = position;
            instance.transform.SetSiblingIndex(piece.transform.GetSiblingIndex() + 1);
            instance.name = prefab.name;

            var link = Undo.AddComponent<BlockoutArtLink>(instance);
            link.Source = piece;

            Undo.RecordObject(piece.gameObject, "Replace blockout piece");
            piece.gameObject.SetActive(false);
            Undo.CollapseUndoOperations(group);

            return new BlockoutReplaceResult(true, $"Replaced '{piece.name}' with '{prefab.name}'.", instance);
        }

        /// <summary>Removes the art and brings the blockout piece back.</summary>
        public static BlockoutReplaceResult Revert(BlockoutArtLink link)
        {
            if (link == null)
            {
                return Fail("There is no art to revert.");
            }

            var source = link.Source;
            if (source == null)
            {
                return Fail("The blockout piece this art replaced no longer exists.");
            }

            var group = Undo.GetCurrentGroup();
            Undo.RecordObject(source.gameObject, "Revert to blockout");
            source.gameObject.SetActive(true);
            var restored = source.gameObject;
            Undo.DestroyObjectImmediate(link.gameObject);
            Undo.CollapseUndoOperations(group);
            return new BlockoutReplaceResult(true, $"Restored '{restored.name}'.", restored);
        }

        /// <summary>Bounds of every renderer of an object, in world space.</summary>
        public static bool TryMeasure(GameObject target, out Bounds bounds)
        {
            bounds = default;
            var found = false;
            foreach (var renderer in target.GetComponentsInChildren<Renderer>())
            {
                if (!found)
                {
                    bounds = renderer.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return found;
        }

        private static BlockoutReplaceResult Fail(string message) => new BlockoutReplaceResult(false, message, null);
    }
}
