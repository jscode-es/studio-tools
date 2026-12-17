using Studio.Runtime.LevelDesign;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Gives a piece the material and colour that belong to its role, unless it has a colour of its own.</summary>
    public static class BlockoutStyler
    {
        /// <summary>Colour a piece should have right now.</summary>
        public static Color ResolveColor(BlockoutPiece piece)
        {
            var colour = piece.UseCustomColor ? piece.Color : BlockoutSettings.instance.GetRoleColor(piece.Role);
            if (piece.IsVolume)
            {
                // Zones and triggers are see-through whatever colour they were given.
                colour.a = BlockoutSettings.instance.VolumeOpacity;
            }
            else
            {
                colour.a = 1f;
            }

            return colour;
        }

        /// <summary>Applies material and colour, recording the changes so they can be undone. Returns false if nothing changed.</summary>
        public static bool Apply(BlockoutPiece piece)
        {
            var changed = false;
            var renderer = piece.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                var material = BlockoutMaterials.Get(piece.IsVolume);
                if (material != null && renderer.sharedMaterial != material)
                {
                    Undo.RecordObject(renderer, "Style blockout piece");
                    renderer.sharedMaterial = material;
                    changed = true;
                }

                var shadows = piece.IsVolume ? ShadowCastingMode.Off : ShadowCastingMode.On;
                var receive = !piece.IsVolume;
                if (renderer.shadowCastingMode != shadows || renderer.receiveShadows != receive)
                {
                    Undo.RecordObject(renderer, "Style blockout piece");
                    renderer.shadowCastingMode = shadows;
                    renderer.receiveShadows = receive;
                    changed = true;
                }
            }

            var colour = ResolveColor(piece);
            if (piece.Color != colour)
            {
                Undo.RecordObject(piece, "Style blockout piece");
                piece.Color = colour;
                EditorUtility.SetDirty(piece);
                changed = true;
            }

            return changed;
        }
    }
}
