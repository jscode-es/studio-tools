using System;
using UnityEngine;

namespace Studio.Runtime.Interaction
{
    /// <summary>How high an interaction point is compared with the player: from the ground up to over their head.</summary>
    public enum HeightBand
    {
        /// <summary>Near the ground. The player would crouch.</summary>
        Low = 0,

        /// <summary>Between the knees and the chest. The natural reach.</summary>
        Mid = 1,

        /// <summary>Around the head. The player would reach up.</summary>
        High = 2,

        /// <summary>Above the head. The player would stretch or stand on their toes.</summary>
        Overhead = 3
    }

    /// <summary>On which side of an interaction point the player stands, seen from the way the point faces.</summary>
    public enum ApproachSide
    {
        Front = 0,
        Back = 1,
        Left = 2,
        Right = 3
    }

    /// <summary>Where the height bands start, as fractions of the player's body height.</summary>
    [Serializable]
    public struct HeightThresholds
    {
        [Tooltip("Points below this fraction of the body height are Low.")]
        [Range(0f, 1f)] public float lowMax;

        [Tooltip("Points below this fraction are Mid.")]
        [Range(0f, 2f)] public float midMax;

        [Tooltip("Points below this fraction are High. Above it they are Overhead.")]
        [Range(0f, 2f)] public float highMax;

        public static HeightThresholds Default => new HeightThresholds { lowMax = 0.45f, midMax = 0.9f, highMax = 1.15f };
    }

    /// <summary>What an interaction looks like from the player: how far, how high, from which side. Read it to choose an animation.</summary>
    public readonly struct InteractionContext
    {
        public InteractionContext(float distance, float horizontalDistance, float relativeHeight, HeightBand band, ApproachSide side, float angleFromFront)
        {
            Distance = distance;
            HorizontalDistance = horizontalDistance;
            RelativeHeight = relativeHeight;
            Band = band;
            Side = side;
            AngleFromFront = angleFromFront;
        }

        /// <summary>Straight-line distance from the player to the point, in metres.</summary>
        public float Distance { get; }

        /// <summary>Distance on the ground plane, ignoring height.</summary>
        public float HorizontalDistance { get; }

        /// <summary>Height of the point above the player's feet, in metres. Negative below them.</summary>
        public float RelativeHeight { get; }

        public HeightBand Band { get; }

        public ApproachSide Side { get; }

        /// <summary>The angle between the way the point faces and the direction to the player, from 0 (in front) to 180 (behind).</summary>
        public float AngleFromFront { get; }
    }

    /// <summary>The maths of an interaction point. Pure functions, no scene access, so they can be tested.</summary>
    public static class InteractionGeometry
    {
        /// <summary>Angle that still counts as standing in front of a point.</summary>
        public const float FrontHalfAngle = 45f;

        /// <summary>Angle beyond which the player is behind a point.</summary>
        public const float BackHalfAngle = 135f;

        public static InteractionContext Evaluate(
            Vector3 playerFeet,
            Vector3 pointPosition,
            Vector3 pointForward,
            float bodyHeight,
            HeightThresholds thresholds)
        {
            var toPoint = pointPosition - playerFeet;
            var horizontalDistance = new Vector2(toPoint.x, toPoint.z).magnitude;
            var relativeHeight = toPoint.y;
            var distance = toPoint.magnitude;

            var angle = AngleFromFront(pointPosition, pointForward, playerFeet);
            var side = SideOf(pointPosition, pointForward, playerFeet, angle);
            return new InteractionContext(distance, horizontalDistance, relativeHeight, Classify(relativeHeight, bodyHeight, thresholds), side, angle);
        }

        /// <summary>The height band of a point, using the fractions of the body height.</summary>
        public static HeightBand Classify(float relativeHeight, float bodyHeight, HeightThresholds thresholds)
        {
            var height = Mathf.Max(0.01f, bodyHeight);
            var fraction = relativeHeight / height;
            if (fraction < thresholds.lowMax)
            {
                return HeightBand.Low;
            }

            if (fraction < thresholds.midMax)
            {
                return HeightBand.Mid;
            }

            return fraction <= thresholds.highMax ? HeightBand.High : HeightBand.Overhead;
        }

        /// <summary>
        /// The angle on the ground plane between the way the point faces and the direction from the point to the player.
        /// 0 means the player stands right in front of it. A player on the point itself counts as in front.
        /// </summary>
        public static float AngleFromFront(Vector3 pointPosition, Vector3 pointForward, Vector3 playerPosition)
        {
            var forward = Flatten(pointForward);
            var toPlayer = Flatten(playerPosition - pointPosition);
            if (forward.sqrMagnitude < 0.0001f || toPlayer.sqrMagnitude < 0.0001f)
            {
                return 0f;
            }

            return Vector3.Angle(forward, toPlayer);
        }

        public static ApproachSide SideOf(Vector3 pointPosition, Vector3 pointForward, Vector3 playerPosition, float angleFromFront)
        {
            if (angleFromFront <= FrontHalfAngle)
            {
                return ApproachSide.Front;
            }

            if (angleFromFront >= BackHalfAngle)
            {
                return ApproachSide.Back;
            }

            var forward = Flatten(pointForward);
            var toPlayer = Flatten(playerPosition - pointPosition);
            return Vector3.Cross(forward, toPlayer).y > 0f ? ApproachSide.Right : ApproachSide.Left;
        }

        /// <summary>
        /// True when the player stands within the allowed angle in front of the point. 180 or more accepts any side; 0 or
        /// less is treated as 180, so an unset value never blocks an interaction.
        /// </summary>
        public static bool IsApproachAllowed(float angleFromFront, float allowedAngle)
        {
            if (allowedAngle <= 0f || allowedAngle >= 180f)
            {
                return true;
            }

            return angleFromFront <= allowedAngle;
        }

        public static bool IsWithinReach(float relativeHeight, float minReach, float maxReach)
        {
            return relativeHeight >= minReach && relativeHeight <= maxReach;
        }

        private static Vector3 Flatten(Vector3 vector)
        {
            return new Vector3(vector.x, 0f, vector.z);
        }
    }
}
