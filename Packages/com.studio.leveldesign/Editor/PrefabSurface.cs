using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Finds the surface under a ray, ignoring what has already been painted so prefabs never stack on each other.</summary>
    public static class PrefabSurface
    {
        private const float MaxDistance = 10000f;

        /// <summary>
        /// Looks first at colliders, then at any visible mesh in the scene, and finally at the ground plane (y = 0)
        /// when the ray points downwards.
        /// </summary>
        /// <param name="ray">The ray to cast.</param>
        /// <param name="ignoreRoot">Hits on this object and its children are skipped. May be null.</param>
        public static bool TryHit(Ray ray, Transform ignoreRoot, out Vector3 point, out Vector3 normal)
        {
            var hits = Physics.RaycastAll(ray, MaxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            point = Vector3.zero;
            normal = Vector3.up;
            var found = false;
            foreach (var hit in hits)
            {
                if (hit.distance < best && !IsUnder(hit.transform, ignoreRoot))
                {
                    best = hit.distance;
                    point = hit.point;
                    normal = hit.normal;
                    found = true;
                }
            }

            if (found)
            {
                return true;
            }

            // Meshes without a collider, such as the pieces of a model.
            var snapped = HandleUtility.RaySnap(ray);
            if (snapped is RaycastHit meshHit && !IsUnder(meshHit.transform, ignoreRoot))
            {
                point = meshHit.point;
                normal = meshHit.normal;
                return true;
            }

            var ground = new Plane(Vector3.up, Vector3.zero);
            if (ground.Raycast(ray, out var distance) && distance > 0f)
            {
                point = ray.GetPoint(distance);
                normal = Vector3.up;
                return true;
            }

            return false;
        }

        private static bool IsUnder(Transform candidate, Transform root)
        {
            return root != null && candidate != null && candidate.IsChildOf(root);
        }

        /// <summary>Positions of the children of a container that lie within a radius of a point, as offsets on the plane of a brush.</summary>
        public static List<Vector2> NearbyOffsets(Transform container, Vector3 centre, Vector3 first, Vector3 second, float radius)
        {
            var result = new List<Vector2>();
            if (container == null)
            {
                return result;
            }

            var limit = radius * 2f;
            foreach (Transform child in container)
            {
                var offset = child.position - centre;
                if (offset.sqrMagnitude > limit * limit)
                {
                    continue;
                }

                result.Add(new Vector2(Vector3.Dot(offset, first), Vector3.Dot(offset, second)));
            }

            return result;
        }
    }
}
