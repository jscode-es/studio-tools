using System;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>The settings a decal prefab or a decal in the scene is made with.</summary>
    [Serializable]
    public sealed class DecalOptions
    {
        public const string DefaultFolder = "Assets/_Project/Decals";

        public float Width = 2f;
        public float Height = 2f;

        /// <summary>How deep the projection box is, in metres. Deeper reaches over bumps and onto steps.</summary>
        public float Depth = 1f;

        public float DrawDistance = 60f;

        /// <summary>Fraction of the draw distance where the decal starts to fade out (0 to 1).</summary>
        public float FadeScale = 0.9f;

        /// <summary>Surfaces tilted more than this many degrees from the projection start to lose the decal (0 to 180).</summary>
        public float StartAngleFade = 180f;

        public float EndAngleFade = 180f;

        public string Folder = DefaultFolder;

        public DecalOptions Clamped()
        {
            return new DecalOptions
            {
                Width = Math.Max(0.05f, Width),
                Height = Math.Max(0.05f, Height),
                Depth = Math.Max(DecalGeometry.MinDepth, Depth),
                DrawDistance = Math.Max(1f, DrawDistance),
                FadeScale = Math.Min(1f, Math.Max(0f, FadeScale)),
                StartAngleFade = Math.Min(180f, Math.Max(0f, StartAngleFade)),
                EndAngleFade = Math.Min(180f, Math.Max(0f, EndAngleFade)),
                Folder = string.IsNullOrWhiteSpace(Folder) ? DefaultFolder : Folder.Trim().TrimEnd('/'),
            };
        }
    }
}
