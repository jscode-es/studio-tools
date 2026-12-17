using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>
    /// Decides whether a prefab may stand on a surface point, from the slope of the surface and its height.
    /// Pure maths with no scene access, so it can be tested without a scene.
    /// </summary>
    public readonly struct PlacementMask
    {
        public const float MaxSlopeLimit = 90f;

        public PlacementMask(float minSlope, float maxSlope, bool useHeightRange, float minHeight, float maxHeight)
        {
            MinSlope = Mathf.Clamp(minSlope, 0f, MaxSlopeLimit);
            MaxSlope = Mathf.Clamp(maxSlope, 0f, MaxSlopeLimit);
            UseHeightRange = useHeightRange;
            MinHeight = Mathf.Min(minHeight, maxHeight);
            MaxHeight = Mathf.Max(minHeight, maxHeight);
        }

        /// <summary>Gentlest slope in degrees that is allowed. 0 allows flat ground.</summary>
        public float MinSlope { get; }

        /// <summary>Steepest slope in degrees that is allowed. 90 allows any surface.</summary>
        public float MaxSlope { get; }

        public bool UseHeightRange { get; }

        public float MinHeight { get; }

        public float MaxHeight { get; }

        /// <summary>A mask that allows everything.</summary>
        public static PlacementMask Open => new PlacementMask(0f, MaxSlopeLimit, false, 0f, 0f);

        public bool IsOpen => MinSlope <= 0f && MaxSlope >= MaxSlopeLimit && !UseHeightRange;

        /// <summary>Angle in degrees between the surface normal and straight up. 0 is flat ground.</summary>
        public static float SlopeOf(Vector3 normal)
        {
            if (normal.sqrMagnitude < 1e-8f)
            {
                return 0f;
            }

            return Vector3.Angle(normal.normalized, Vector3.up);
        }

        public bool Allows(Vector3 position, Vector3 normal)
        {
            var slope = SlopeOf(normal);
            if (slope < MinSlope || slope > MaxSlope)
            {
                return false;
            }

            return !UseHeightRange || (position.y >= MinHeight && position.y <= MaxHeight);
        }
    }
}
