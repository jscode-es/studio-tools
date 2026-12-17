using System;

namespace Studio.Editor.Modules.SceneAuditor
{
    /// <summary>Immutable copy of the settings used by one audit, so the analysis never reads global state.</summary>
    public sealed class SceneAuditorRules
    {
        public SceneAuditorRules(
            PlatformBudget budget,
            int topCount,
            int lodTriangleThreshold,
            int simpleColliderMaxTriangles,
            int heavyColliderTriangles,
            float warningRatio,
            SceneObjectSort sort)
        {
            Budget = (budget ?? new PlatformBudget()).Clone();
            TopCount = Math.Max(1, topCount);
            LodTriangleThreshold = Math.Max(0, lodTriangleThreshold);
            SimpleColliderMaxTriangles = Math.Max(0, simpleColliderMaxTriangles);
            HeavyColliderTriangles = Math.Max(0, heavyColliderTriangles);
            WarningRatio = Math.Min(1f, Math.Max(0f, warningRatio));
            Sort = sort;
        }

        public PlatformBudget Budget { get; }

        /// <summary>How many objects the "most expensive" list holds.</summary>
        public int TopCount { get; }

        /// <summary>Renderers with at least this many triangles and no LOD group are suggested for LODs. 0 disables the check.</summary>
        public int LodTriangleThreshold { get; }

        /// <summary>Mesh colliders on meshes with at most this many triangles are suggested to become primitive colliders. 0 disables the check.</summary>
        public int SimpleColliderMaxTriangles { get; }

        /// <summary>Non-convex mesh colliders above this many triangles are flagged as heavy. 0 disables the check.</summary>
        public int HeavyColliderTriangles { get; }

        /// <summary>A metric turns yellow when it reaches this fraction of its limit.</summary>
        public float WarningRatio { get; }

        public SceneObjectSort Sort { get; }

        public SceneAuditorRules WithSort(SceneObjectSort sort)
        {
            return new SceneAuditorRules(Budget, TopCount, LodTriangleThreshold, SimpleColliderMaxTriangles, HeavyColliderTriangles, WarningRatio, sort);
        }

        public SceneAuditorRules WithBudget(PlatformBudget budget)
        {
            return new SceneAuditorRules(budget, TopCount, LodTriangleThreshold, SimpleColliderMaxTriangles, HeavyColliderTriangles, WarningRatio, Sort);
        }
    }
}
