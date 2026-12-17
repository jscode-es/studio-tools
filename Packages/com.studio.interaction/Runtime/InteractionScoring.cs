using UnityEngine;

namespace Studio.Runtime.Interaction
{
    /// <summary>Ranks the candidates the player could use. Pure maths, no scene access.</summary>
    public static class InteractionScoring
    {
        /// <summary>
        /// Scores one candidate. Returns false when it is too far or outside the allowed angle. A higher priority
        /// always wins over distance and angle; then the nearer and the more centred one wins.
        /// </summary>
        /// <param name="distance">Distance from the player to the candidate, in metres.</param>
        /// <param name="maxDistance">Furthest distance the candidate can be used from.</param>
        /// <param name="angleDegrees">Angle between where the player faces and the candidate.</param>
        /// <param name="maxAngleDegrees">Half-angle of the allowed cone. 180 or more accepts any direction.</param>
        public static bool TryScore(float distance, float maxDistance, float angleDegrees, float maxAngleDegrees, int priority, out float score)
        {
            score = float.NegativeInfinity;
            if (maxDistance <= 0f || distance > maxDistance)
            {
                return false;
            }

            var limit = maxAngleDegrees <= 0f ? 180f : Mathf.Min(maxAngleDegrees, 180f);
            var angle = Mathf.Clamp(angleDegrees, 0f, 180f);
            if (angle > limit)
            {
                return false;
            }

            var nearness = 1f - Mathf.Clamp01(Mathf.Max(0f, distance) / maxDistance);
            var centring = 1f - Mathf.Clamp01(angle / limit);
            score = priority * 1000f + nearness * 10f + centring * 5f;
            return true;
        }
    }
}
