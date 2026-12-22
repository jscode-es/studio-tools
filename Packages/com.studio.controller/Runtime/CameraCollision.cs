using UnityEngine;

namespace Studio.Runtime.Controller
{
    /// <summary>
    /// Finds what blocks the view between the player and its camera. The body of the player never counts: the camera
    /// follows with a small delay, so when the player runs towards the camera its own capsule is in the way.
    /// </summary>
    public static class CameraCollision
    {
        private const int InitialHits = 16;

        private static RaycastHit[] _hits = new RaycastHit[InitialHits];

        /// <summary>
        /// Sweeps a sphere and returns the distance to the nearest collider that is not part of
        /// <paramref name="ignoredRoot"/> or its children. Colliders that already touch the sphere where the sweep
        /// starts are skipped, as <see cref="Physics.SphereCast(Ray, float)"/> does.
        /// </summary>
        public static bool TryFindObstacle(
            Vector3 origin,
            float radius,
            Vector3 direction,
            float maxDistance,
            LayerMask layers,
            Transform ignoredRoot,
            out float distance)
        {
            var count = Sweep(origin, radius, direction, maxDistance, layers);
            var found = false;
            distance = 0f;

            for (var i = 0; i < count; i++)
            {
                var hit = _hits[i];

                // Unity reports a distance of exactly zero for what overlaps the sphere at the start.
                if (hit.distance <= 0f || (found && hit.distance >= distance))
                {
                    continue;
                }

                if (ignoredRoot != null && hit.collider.transform.IsChildOf(ignoredRoot))
                {
                    continue;
                }

                distance = hit.distance;
                found = true;
            }

            return found;
        }

        private static int Sweep(Vector3 origin, float radius, Vector3 direction, float maxDistance, LayerMask layers)
        {
            while (true)
            {
                var count = Physics.SphereCastNonAlloc(origin, radius, direction, _hits, maxDistance, layers, QueryTriggerInteraction.Ignore);
                if (count < _hits.Length)
                {
                    return count;
                }

                // The hits come in no particular order, so a full buffer could be missing the nearest one.
                _hits = new RaycastHit[_hits.Length * 2];
            }
        }
    }
}
