using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>
    /// Where a decal projector goes so that it lies on a surface. A decal projects along its local +Z through a box
    /// that starts at the projector and is <c>depth</c> metres deep, so the box has to start a little above the
    /// surface and reach well below it, to cover bumps.
    /// </summary>
    public static class DecalGeometry
    {
        /// <summary>The part of the depth that sits in front of the surface; the rest goes into it.</summary>
        public const float LiftFraction = 0.25f;

        public const float MinDepth = 0.05f;

        /// <summary>How far above the surface the projector sits.</summary>
        public static float Lift(float depth)
        {
            return Mathf.Max(depth, MinDepth) * LiftFraction;
        }

        /// <summary>
        /// Position and rotation of a projector that lies on the surface at <paramref name="point"/>. The projection
        /// goes into the surface; <paramref name="rollDegrees"/> turns the picture around the normal.
        /// </summary>
        public static void FreePose(Vector3 point, Vector3 normal, float depth, float rollDegrees, out Vector3 position, out Quaternion rotation)
        {
            normal = normal.sqrMagnitude < 1e-8f ? Vector3.up : normal.normalized;
            position = point + normal * Lift(depth);
            var up = Mathf.Abs(Vector3.Dot(normal, Vector3.up)) > 0.99f ? Vector3.forward : Vector3.up;
            rotation = Quaternion.LookRotation(-normal, up) * Quaternion.Euler(0f, 0f, rollDegrees);
        }

        /// <summary>
        /// Rotation of the projector inside a prefab whose root is aligned so that its up axis is the surface normal
        /// (as the Prefab Painter does): the projection goes down the root's -Y.
        /// </summary>
        public static Quaternion PrefabProjectorRotation()
        {
            return Quaternion.Euler(90f, 0f, 0f);
        }

        /// <summary>Position of the projector inside such a prefab.</summary>
        public static Vector3 PrefabProjectorPosition(float depth)
        {
            return new Vector3(0f, Lift(depth), 0f);
        }

        /// <summary>The middle of the projection box, in the projector's own space. A projector's box starts at its origin.</summary>
        public static Vector3 BoxPivot(float depth)
        {
            return new Vector3(0f, 0f, Mathf.Max(depth, MinDepth) * 0.5f);
        }
    }
}
