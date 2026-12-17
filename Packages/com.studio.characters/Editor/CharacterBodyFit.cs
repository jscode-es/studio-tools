using UnityEngine;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>The capsule of a character, in metres, with the feet at the origin.</summary>
    public readonly struct CharacterBody
    {
        public CharacterBody(float height, float radius, float stepHeight)
        {
            Height = height;
            Radius = radius;
            StepHeight = stepHeight;
        }

        public float Height { get; }

        public float Radius { get; }

        public float StepHeight { get; }

        public Vector3 Center => new Vector3(0f, Height * 0.5f, 0f);
    }

    /// <summary>Works out a good capsule from the height of a model.</summary>
    public static class CharacterBodyFit
    {
        public const float DefaultHeight = 1.8f;

        public static CharacterBody Fit(float modelHeight)
        {
            var height = modelHeight > 0.5f ? modelHeight : DefaultHeight;

            // A T-pose is far wider than the character, so the width of the mesh says nothing: use proportions.
            var radius = Mathf.Clamp(height * 0.2f, 0.2f, 0.6f);
            radius = Mathf.Min(radius, height * 0.5f - 0.01f);
            var step = Mathf.Min(0.35f, height * 0.2f);
            return new CharacterBody(height, radius, step);
        }
    }
}
