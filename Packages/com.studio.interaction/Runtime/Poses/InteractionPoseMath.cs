using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Interaction
{
    public enum PoseHand
    {
        Left = 0,

        Right = 1
    }

    /// <summary>One pose of an Animator for one height band, used when the Animator plays states instead of reading parameters.</summary>
    [System.Serializable]
    public struct PoseEntry
    {
        [Tooltip("The height of the interaction point this pose is for.")]
        public HeightBand band;

        [Tooltip("The name of the Animator state to play, for example 'Reach High'.")]
        public string state;
    }

    /// <summary>The maths of the pose and hand IK, separate from the components so it can be tested.</summary>
    public static class InteractionPoseMath
    {
        /// <summary>The hand closer to the point: the right one when the point is on the player's right side (or straight ahead).</summary>
        public static PoseHand ChooseHand(float lateralOffset)
        {
            return lateralOffset >= 0f ? PoseHand.Right : PoseHand.Left;
        }

        /// <summary>1 while the point is within <paramref name="fullReach"/> of the shoulder, falling to 0 at <paramref name="maxReach"/>.</summary>
        public static float ReachWeight(float distance, float fullReach, float maxReach)
        {
            if (maxReach <= fullReach)
            {
                return distance <= fullReach ? 1f : 0f;
            }

            if (distance <= fullReach)
            {
                return 1f;
            }

            if (distance >= maxReach)
            {
                return 0f;
            }

            return 1f - (distance - fullReach) / (maxReach - fullReach);
        }

        /// <summary>Moves a weight towards its target at a fixed speed per second, never overshooting.</summary>
        public static float MoveWeight(float current, float target, float speedPerSecond, float deltaTime)
        {
            return Mathf.MoveTowards(current, Mathf.Clamp01(target), Mathf.Max(0f, speedPerSecond) * Mathf.Max(0f, deltaTime));
        }

        /// <summary>
        /// The entry for a band. When the band has none, the nearest band that has one is used (a lower band wins a tie), so a
        /// set with only Low and High still answers for Mid. False when no entry has a state name.
        /// </summary>
        public static bool TrySelectPose(IReadOnlyList<PoseEntry> entries, HeightBand band, out PoseEntry pose)
        {
            pose = default;
            if (entries == null)
            {
                return false;
            }

            var bestDistance = int.MaxValue;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (string.IsNullOrWhiteSpace(entry.state))
                {
                    continue;
                }

                var distance = Mathf.Abs((int)entry.band - (int)band);
                if (distance < bestDistance || (distance == bestDistance && (int)entry.band < (int)pose.band))
                {
                    bestDistance = distance;
                    pose = entry;
                }
            }

            return bestDistance != int.MaxValue;
        }
    }
}
