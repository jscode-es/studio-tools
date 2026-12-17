using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Works out where a piece dropped into the scene view should go.</summary>
    public static class BlockoutDropPlacement
    {
        /// <summary>Normals pointing at least this far up count as a floor or a top face the piece can stand on.</summary>
        public const float UpwardNormalY = 0.7f;

        private const float FallbackDistance = 10f;

        /// <summary>
        /// Chooses the position of the base centre of the piece.
        /// On an upward-facing surface the piece stands exactly on it (only x and z snap to the grid, so stacking is seamless).
        /// On any other surface, or on the ground plane when nothing was hit, all three axes snap.
        /// </summary>
        /// <param name="ray">The ray under the mouse.</param>
        /// <param name="grid">Grid cell size in metres.</param>
        /// <param name="hitSurface">Whether the ray hit scene geometry.</param>
        /// <param name="hitPoint">Where it hit.</param>
        /// <param name="hitNormal">The surface normal there.</param>
        public static Vector3 Resolve(Ray ray, float grid, bool hitSurface, Vector3 hitPoint, Vector3 hitNormal)
        {
            if (hitSurface)
            {
                if (hitNormal.y >= UpwardNormalY)
                {
                    return new Vector3(
                        BlockoutPlacer.Snap(hitPoint.x, grid),
                        Mathf.Round(hitPoint.y * 1000f) / 1000f,
                        BlockoutPlacer.Snap(hitPoint.z, grid));
                }

                return BlockoutPlacer.Snap(hitPoint, grid);
            }

            var ground = new Plane(Vector3.up, Vector3.zero);
            var point = ground.Raycast(ray, out var distance) && distance > 0f ? ray.GetPoint(distance) : ray.GetPoint(FallbackDistance);
            return new Vector3(BlockoutPlacer.Snap(point.x, grid), 0f, BlockoutPlacer.Snap(point.z, grid));
        }
    }
}
