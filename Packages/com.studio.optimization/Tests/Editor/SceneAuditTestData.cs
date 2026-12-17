namespace Studio.Editor.Modules.SceneAuditor.Tests
{
    /// <summary>Small builders so each test only states what it cares about.</summary>
    internal static class SceneAuditTestData
    {
        public static SceneRenderableInfo Renderable(string name, int triangles, params string[] materials)
        {
            var info = new SceneRenderableInfo(name, "Root/" + name, null) { Triangles = triangles, MeshKey = "mesh_" + name };
            info.MaterialKeys.AddRange(materials);
            return info;
        }

        public static PlatformBudget Budget(
            int triangles = 0,
            int drawCalls = 0,
            int materials = 0,
            int textureMb = 0,
            int meshMb = 0,
            int lights = 0,
            int shadowLights = 0)
        {
            return new PlatformBudget
            {
                Name = "Test",
                MaxTriangles = triangles,
                MaxDrawCalls = drawCalls,
                MaxMaterials = materials,
                MaxTextureMemoryMB = textureMb,
                MaxMeshMemoryMB = meshMb,
                MaxRealtimeLights = lights,
                MaxShadowLights = shadowLights,
            };
        }

        public static SceneAuditorRules Rules(
            PlatformBudget budget = null,
            int top = 20,
            int lodThreshold = 5000,
            int simpleCollider = 24,
            int heavyCollider = 10000,
            float warningRatio = 0.75f,
            SceneObjectSort sort = SceneObjectSort.Triangles)
        {
            return new SceneAuditorRules(budget ?? Budget(), top, lodThreshold, simpleCollider, heavyCollider, warningRatio, sort);
        }

        public static SceneMetric Metric(SceneAuditReport report, SceneMetricId id)
        {
            foreach (var metric in report.Metrics)
            {
                if (metric.Id == id)
                {
                    return metric;
                }
            }

            throw new System.InvalidOperationException("Metric not found: " + id);
        }

        public static SceneFinding Finding(SceneAuditReport report, string id)
        {
            foreach (var finding in report.Findings)
            {
                if (finding.Id == id)
                {
                    return finding;
                }
            }

            return null;
        }
    }
}
