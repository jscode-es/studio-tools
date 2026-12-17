using System.Collections.Generic;
using System.Linq;
using Studio.Runtime.LevelDesign;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Scene-wide helpers: find, show, hide and restyle every blockout piece.</summary>
    public static class BlockoutSceneTools
    {
        /// <summary>Every active piece in the loaded scenes.</summary>
        public static List<BlockoutPiece> FindAll()
        {
            return Object.FindObjectsByType<BlockoutPiece>(FindObjectsInactive.Exclude).ToList();
        }

        public static int SelectAll()
        {
            var objects = FindAll().Select(piece => piece.gameObject).ToArray();
            Selection.objects = objects;
            return objects.Length;
        }

        /// <summary>Shows or hides every piece in the scene view, so the art can be judged without the greybox.</summary>
        public static int SetVisible(bool visible)
        {
            var objects = FindAll().Select(piece => piece.gameObject).ToArray();
            if (visible)
            {
                SceneVisibilityManager.instance.Show(objects, false);
            }
            else
            {
                SceneVisibilityManager.instance.Hide(objects, false);
            }

            return objects.Length;
        }

        /// <summary>Re-applies role colours and materials to every piece that does not have a colour of its own.</summary>
        public static int RestyleAll()
        {
            var group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Update blockout colours");
            var changed = 0;
            foreach (var piece in FindAll())
            {
                if (BlockoutStyler.Apply(piece))
                {
                    changed++;
                }
            }

            Undo.CollapseUndoOperations(group);
            return changed;
        }

        /// <summary>Gives the selected pieces a colour of their own.</summary>
        public static int SetCustomColor(IEnumerable<BlockoutPiece> pieces, Color color)
        {
            var count = 0;
            foreach (var piece in pieces)
            {
                Undo.RecordObject(piece, "Set blockout colour");
                piece.SetCustomColor(color);
                BlockoutStyler.Apply(piece);
                EditorUtility.SetDirty(piece);
                count++;
            }

            return count;
        }

        /// <summary>Takes the selected pieces back to the colour of their role.</summary>
        public static int ResetColor(IEnumerable<BlockoutPiece> pieces)
        {
            var count = 0;
            foreach (var piece in pieces)
            {
                Undo.RecordObject(piece, "Reset blockout colour");
                piece.UseCustomColor = false;
                BlockoutStyler.Apply(piece);
                EditorUtility.SetDirty(piece);
                count++;
            }

            return count;
        }

        /// <summary>Moves the transform scale into the piece size so the transform goes back to one.</summary>
        public static bool BakeScale(BlockoutPiece piece)
        {
            var scale = piece.transform.localScale;
            if (scale == Vector3.one)
            {
                return false;
            }

            Undo.RecordObject(piece.transform, "Bake blockout scale");
            Undo.RecordObject(piece, "Bake blockout scale");
            piece.Size = Vector3.Scale(piece.Size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            piece.transform.localScale = Vector3.one;
            return true;
        }

        /// <summary>Rounds the piece size to the grid. Thin axes (under half a cell, such as a wall's thickness) are left alone.</summary>
        public static void SnapSizeToGrid(BlockoutPiece piece)
        {
            var grid = BlockoutSettings.instance.GridSize;
            Undo.RecordObject(piece, "Snap blockout size");
            var size = piece.Size;
            piece.Size = new Vector3(SnapAxis(size.x, grid), SnapAxis(size.y, grid), SnapAxis(size.z, grid));
        }

        /// <summary>Snaps one axis of a size to the grid; thin axes are kept as they are.</summary>
        public static float SnapAxis(float value, float grid)
        {
            return value < grid * 0.5f ? value : Mathf.Max(grid, BlockoutPlacer.Snap(value, grid));
        }
    }
}
