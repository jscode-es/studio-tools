using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>
    /// Reads the speeds of a Character Controller profile without referencing its package, so the blend between
    /// walk and run in the generated Animator matches the real movement.
    /// </summary>
    public static class ControllerProfileReader
    {
        public const float DefaultWalkSpeed = 4f;
        public const float DefaultRunSpeed = 7f;
        public const float DefaultCrouchSpeed = 2f;

        /// <summary>True when the asset is a controller profile and its speeds could be read.</summary>
        public static bool TryRead(Object asset, out float walk, out float run, out float crouch)
        {
            walk = DefaultWalkSpeed;
            run = DefaultRunSpeed;
            crouch = DefaultCrouchSpeed;

            if (asset == null || asset.GetType().Name != "ControllerProfile")
            {
                return false;
            }

            using (var serialized = new SerializedObject(asset))
            {
                var walkProperty = serialized.FindProperty("_movement.WalkSpeed");
                var runProperty = serialized.FindProperty("_movement.RunSpeed");
                var crouchProperty = serialized.FindProperty("_movement.CrouchSpeed");
                if (walkProperty == null || runProperty == null || crouchProperty == null)
                {
                    return false;
                }

                walk = walkProperty.floatValue;
                run = runProperty.floatValue;
                crouch = crouchProperty.floatValue;
                return true;
            }
        }
    }
}
