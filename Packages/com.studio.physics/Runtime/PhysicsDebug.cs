using UnityEngine;

namespace Studio.Runtime.PhysicsTools
{
    /// <summary>
    /// Drop-in versions of <c>Physics.Raycast</c>, <c>Physics.SphereCast</c> and <c>Physics.Linecast</c> that also show
    /// the query in the <see cref="PhysicsDebugger"/>. Unity gives no way to see the queries other code makes, so the code
    /// you want to inspect has to call these. In a build they are plain calls with no extra cost.
    /// </summary>
    public static class PhysicsDebug
    {
        private const float DrawnLengthLimit = 100f;

        public static bool Raycast(
            Vector3 origin,
            Vector3 direction,
            out RaycastHit hit,
            float maxDistance = Mathf.Infinity,
            int layerMask = Physics.DefaultRaycastLayers,
            QueryTriggerInteraction queryTriggerInteraction = QueryTriggerInteraction.UseGlobal)
        {
            var result = Physics.Raycast(origin, direction, out hit, maxDistance, layerMask, queryTriggerInteraction);
#if UNITY_EDITOR
            Record(origin, direction, maxDistance, 0f, result, hit);
#endif
            return result;
        }

        public static bool SphereCast(
            Vector3 origin,
            float radius,
            Vector3 direction,
            out RaycastHit hit,
            float maxDistance = Mathf.Infinity,
            int layerMask = Physics.DefaultRaycastLayers,
            QueryTriggerInteraction queryTriggerInteraction = QueryTriggerInteraction.UseGlobal)
        {
            var result = Physics.SphereCast(origin, radius, direction, out hit, maxDistance, layerMask, queryTriggerInteraction);
#if UNITY_EDITOR
            Record(origin, direction, maxDistance, radius, result, hit);
#endif
            return result;
        }

        public static bool Linecast(
            Vector3 start,
            Vector3 end,
            out RaycastHit hit,
            int layerMask = Physics.DefaultRaycastLayers,
            QueryTriggerInteraction queryTriggerInteraction = QueryTriggerInteraction.UseGlobal)
        {
            var result = Physics.Linecast(start, end, out hit, layerMask, queryTriggerInteraction);
#if UNITY_EDITOR
            PhysicsDebugData.AddRay(start, result ? hit.point : end, 0f, result);
#endif
            return result;
        }

#if UNITY_EDITOR
        private static void Record(Vector3 origin, Vector3 direction, float maxDistance, float radius, bool result, RaycastHit hit)
        {
            if (!PhysicsDebugData.Recording)
            {
                return;
            }

            var end = result ? hit.point : origin + direction.normalized * Mathf.Min(maxDistance, DrawnLengthLimit);
            PhysicsDebugData.AddRay(origin, end, radius, result);
        }
#endif
    }
}
