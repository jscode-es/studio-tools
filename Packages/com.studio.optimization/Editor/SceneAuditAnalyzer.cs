using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Studio.Editor.Modules.SceneAuditor
{
    /// <summary>
    /// Turns a <see cref="SceneSnapshot"/> into a <see cref="SceneAuditReport"/>. Pure logic: it never touches the scene,
    /// so it can be re-run when the platform or the sort order changes without gathering the scene again.
    /// </summary>
    public static class SceneAuditAnalyzer
    {
        private const long BytesPerMegabyte = 1024L * 1024L;

        public static BudgetStatus Evaluate(long value, long limit, float warningRatio)
        {
            if (limit <= 0)
            {
                return BudgetStatus.NotSet;
            }

            if (value > limit)
            {
                return BudgetStatus.Over;
            }

            return value >= limit * (double)warningRatio ? BudgetStatus.Warning : BudgetStatus.Ok;
        }

        public static SceneAuditReport Analyze(SceneSnapshot snapshot, SceneAuditorRules rules)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            var counted = new List<SceneRenderableInfo>();
            foreach (var renderable in snapshot.Renderables)
            {
                if (!renderable.IsSecondaryLod)
                {
                    counted.Add(renderable);
                }
            }

            long triangles = 0;
            var drawCalls = 0L;
            var staticMaterials = new HashSet<string>(StringComparer.Ordinal);
            var materials = new HashSet<string>(StringComparer.Ordinal);
            var textures = new HashSet<string>(StringComparer.Ordinal);
            var meshes = new HashSet<string>(StringComparer.Ordinal);

            foreach (var renderable in counted)
            {
                triangles += renderable.Triangles;

                if (renderable.IsStaticBatched)
                {
                    foreach (var key in renderable.MaterialKeys)
                    {
                        staticMaterials.Add(key);
                    }
                }
                else
                {
                    drawCalls += renderable.MaterialKeys.Count;
                }

                foreach (var key in renderable.MaterialKeys)
                {
                    materials.Add(key);
                }

                foreach (var key in renderable.TextureKeys)
                {
                    textures.Add(key);
                }

                if (!string.IsNullOrEmpty(renderable.MeshKey))
                {
                    meshes.Add(renderable.MeshKey);
                }
            }

            drawCalls += staticMaterials.Count;

            var realtimeLights = 0;
            var shadowLights = 0;
            foreach (var light in snapshot.Lights)
            {
                if (light.IsRealtime)
                {
                    realtimeLights++;
                }

                if (light.HasRealtimeShadows)
                {
                    shadowLights++;
                }
            }

            var budget = rules.Budget;
            var metrics = new List<SceneMetric>
            {
                MakeMetric(SceneMetricId.Triangles, "Triangles", SceneMetricUnit.Count, triangles, budget.MaxTriangles, rules),
                MakeMetric(SceneMetricId.DrawCalls, "Draw calls (estimated)", SceneMetricUnit.Count, drawCalls, budget.MaxDrawCalls, rules),
                MakeMetric(SceneMetricId.Materials, "Materials", SceneMetricUnit.Count, materials.Count, budget.MaxMaterials, rules),
                MakeMetric(SceneMetricId.TextureMemory, "Texture memory", SceneMetricUnit.Bytes, SumBytes(textures, snapshot.TextureBytes), budget.MaxTextureMemoryMB * BytesPerMegabyte, rules),
                MakeMetric(SceneMetricId.MeshMemory, "Mesh memory", SceneMetricUnit.Bytes, SumBytes(meshes, snapshot.MeshBytes), budget.MaxMeshMemoryMB * BytesPerMegabyte, rules),
                MakeMetric(SceneMetricId.RealtimeLights, "Real-time lights", SceneMetricUnit.Count, realtimeLights, budget.MaxRealtimeLights, rules),
                MakeMetric(SceneMetricId.ShadowLights, "Lights with real-time shadows", SceneMetricUnit.Count, shadowLights, budget.MaxShadowLights, rules),
            };

            var shadowStatus = metrics[(int)SceneMetricId.ShadowLights].Status;

            return new SceneAuditReport(
                snapshot.SceneName,
                budget.Name,
                counted.Count,
                metrics,
                BuildTopObjects(counted, snapshot, rules),
                BuildFindings(counted, snapshot, rules, shadowStatus));
        }

        private static SceneMetric MakeMetric(SceneMetricId id, string label, SceneMetricUnit unit, long value, long limit, SceneAuditorRules rules)
        {
            var effectiveLimit = Math.Max(0L, limit);
            return new SceneMetric(id, label, unit, value, effectiveLimit, Evaluate(value, effectiveLimit, rules.WarningRatio));
        }

        private static long SumBytes(HashSet<string> keys, Dictionary<string, long> sizes)
        {
            long total = 0;
            foreach (var key in keys)
            {
                if (sizes.TryGetValue(key, out var bytes))
                {
                    total += bytes;
                }
            }

            return total;
        }

        // ---- Most expensive objects ----

        private static List<SceneObjectRow> BuildTopObjects(List<SceneRenderableInfo> counted, SceneSnapshot snapshot, SceneAuditorRules rules)
        {
            var rows = new List<SceneObjectRow>(counted.Count);
            foreach (var renderable in counted)
            {
                long memory = 0;
                if (!string.IsNullOrEmpty(renderable.MeshKey) && snapshot.MeshBytes.TryGetValue(renderable.MeshKey, out var meshBytes))
                {
                    memory += meshBytes;
                }

                foreach (var key in renderable.TextureKeys)
                {
                    if (snapshot.TextureBytes.TryGetValue(key, out var textureBytes))
                    {
                        memory += textureBytes;
                    }
                }

                rows.Add(new SceneObjectRow(renderable.Name, renderable.Path, renderable.Target, renderable.Triangles, renderable.MaterialKeys.Count, memory));
            }

            var sort = rules.Sort;
            rows.Sort((a, b) =>
            {
                var byCost = CostOf(b, sort).CompareTo(CostOf(a, sort));
                if (byCost != 0)
                {
                    return byCost;
                }

                var byPath = string.CompareOrdinal(a.Path, b.Path);
                return byPath != 0 ? byPath : string.CompareOrdinal(a.Name, b.Name);
            });

            if (rows.Count > rules.TopCount)
            {
                rows.RemoveRange(rules.TopCount, rows.Count - rules.TopCount);
            }

            return rows;
        }

        private static long CostOf(SceneObjectRow row, SceneObjectSort sort)
        {
            switch (sort)
            {
                case SceneObjectSort.DrawCalls:
                    return row.DrawCalls;
                case SceneObjectSort.Memory:
                    return row.MemoryBytes;
                default:
                    return row.Triangles;
            }
        }

        // ---- Suggestions ----

        private static List<SceneFinding> BuildFindings(
            List<SceneRenderableInfo> counted,
            SceneSnapshot snapshot,
            SceneAuditorRules rules,
            BudgetStatus shadowStatus)
        {
            var findings = new List<SceneFinding>();

            AddLodFinding(findings, counted, rules);
            AddStaticBatchingFinding(findings, counted);
            AddColliderFindings(findings, snapshot, rules);
            AddShadowFinding(findings, snapshot, shadowStatus);

            return findings;
        }

        private static void AddLodFinding(List<SceneFinding> findings, List<SceneRenderableInfo> counted, SceneAuditorRules rules)
        {
            if (rules.LodTriangleThreshold <= 0)
            {
                return;
            }

            var targets = new List<UnityEngine.Object>();
            var count = 0;
            foreach (var renderable in counted)
            {
                if (!renderable.IsInLodGroup && renderable.Triangles >= rules.LodTriangleThreshold)
                {
                    count++;
                    targets.Add(renderable.Target);
                }
            }

            if (count > 0)
            {
                var threshold = rules.LodTriangleThreshold.ToString("N0", CultureInfo.InvariantCulture);
                findings.Add(new SceneFinding(
                    "no-lod",
                    SceneFindingSeverity.Info,
                    $"{count} object(s) with {threshold}+ triangles have no LOD group. Distant copies still pay for every triangle.",
                    targets,
                    count));
            }
        }

        private static void AddStaticBatchingFinding(List<SceneFinding> findings, List<SceneRenderableInfo> counted)
        {
            var usage = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var renderable in counted)
            {
                if (!renderable.IsBatchingCandidate || renderable.IsStaticBatched)
                {
                    continue;
                }

                foreach (var key in renderable.MaterialKeys)
                {
                    usage.TryGetValue(key, out var uses);
                    usage[key] = uses + 1;
                }
            }

            var targets = new List<UnityEngine.Object>();
            var count = 0;
            foreach (var renderable in counted)
            {
                if (!renderable.IsBatchingCandidate || renderable.IsStaticBatched)
                {
                    continue;
                }

                // Batching only helps when another candidate shares a material with this one.
                var shared = false;
                foreach (var key in renderable.MaterialKeys)
                {
                    if (usage[key] > 1)
                    {
                        shared = true;
                        break;
                    }
                }

                if (shared)
                {
                    count++;
                    targets.Add(renderable.Target);
                }
            }

            if (count > 0)
            {
                findings.Add(new SceneFinding(
                    "static-batching",
                    SceneFindingSeverity.Info,
                    $"{count} object(s) could be marked Batching Static: they do not move and share materials with other objects. " +
                    "The gain is smaller when the SRP Batcher already handles them.",
                    targets,
                    count));
            }
        }

        private static void AddColliderFindings(List<SceneFinding> findings, SceneSnapshot snapshot, SceneAuditorRules rules)
        {
            var simple = new List<UnityEngine.Object>();
            var heavy = new List<UnityEngine.Object>();

            foreach (var collider in snapshot.MeshColliders)
            {
                if (collider.MeshTriangles <= 0)
                {
                    continue;
                }

                if (rules.SimpleColliderMaxTriangles > 0 && collider.MeshTriangles <= rules.SimpleColliderMaxTriangles)
                {
                    simple.Add(collider.Target);
                }
                else if (rules.HeavyColliderTriangles > 0 && !collider.IsConvex && collider.MeshTriangles > rules.HeavyColliderTriangles)
                {
                    heavy.Add(collider.Target);
                }
            }

            if (simple.Count > 0)
            {
                findings.Add(new SceneFinding(
                    "mesh-collider-simple",
                    SceneFindingSeverity.Info,
                    $"{simple.Count} mesh collider(s) use a mesh of {rules.SimpleColliderMaxTriangles} triangles or fewer. A box, sphere or capsule collider is cheaper.",
                    simple,
                    simple.Count));
            }

            if (heavy.Count > 0)
            {
                var threshold = rules.HeavyColliderTriangles.ToString("N0", CultureInfo.InvariantCulture);
                findings.Add(new SceneFinding(
                    "mesh-collider-heavy",
                    SceneFindingSeverity.Warning,
                    $"{heavy.Count} non-convex mesh collider(s) use more than {threshold} triangles. Use a simplified collision mesh or several primitives.",
                    heavy,
                    heavy.Count));
            }
        }

        private static void AddShadowFinding(List<SceneFinding> findings, SceneSnapshot snapshot, BudgetStatus shadowStatus)
        {
            if (shadowStatus != BudgetStatus.Warning && shadowStatus != BudgetStatus.Over)
            {
                return;
            }

            var targets = new List<UnityEngine.Object>();
            foreach (var light in snapshot.Lights)
            {
                if (light.HasRealtimeShadows)
                {
                    targets.Add(light.Target);
                }
            }

            if (targets.Count > 0)
            {
                findings.Add(new SceneFinding(
                    "realtime-shadows",
                    shadowStatus == BudgetStatus.Over ? SceneFindingSeverity.Warning : SceneFindingSeverity.Info,
                    $"{targets.Count} light(s) render shadows at run time, which is one of the most expensive per-frame costs. Bake or disable shadows on the less important ones.",
                    targets,
                    targets.Count));
            }
        }
    }
}
