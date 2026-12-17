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

        /// <summary>Height that scores best: about the waist of a standing player, in metres above the feet.</summary>
        public const float PreferredHeight = 0.9f;

        /// <summary>
        /// Scores a candidate that has a height, such as an interaction point. It must also lie within the vertical reach of
        /// the player, and among equal candidates the one nearer the natural height wins.
        /// </summary>
        /// <param name="relativeHeight">Height of the candidate above the player's feet.</param>
        /// <param name="minReach">Lowest height the player can use, relative to their feet.</param>
        /// <param name="maxReach">Highest height the player can use, relative to their feet.</param>
        public static bool TryScore(
            float distance,
            float maxDistance,
            float angleDegrees,
            float maxAngleDegrees,
            int priority,
            float relativeHeight,
            float minReach,
            float maxReach,
            out float score)
        {
            if (!TryScore(distance, maxDistance, angleDegrees, maxAngleDegrees, priority, out score))
            {
                return false;
            }

            if (!InteractionGeometry.IsWithinReach(relativeHeight, minReach, maxReach))
            {
                score = float.NegativeInfinity;
                return false;
            }

            var span = Mathf.Max(0.01f, maxReach - minReach);
            var fit = 1f - Mathf.Clamp01(Mathf.Abs(relativeHeight - PreferredHeight) / span);
            score += fit * 2f;
            return true;
        }
    }
}
