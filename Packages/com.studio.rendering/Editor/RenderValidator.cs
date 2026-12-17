using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>
    /// The render checks as plain functions of a <see cref="RenderSnapshot"/>: broken or Built-in shaders, empty material
    /// slots, too many realtime lights, static objects without lightmap UVs, scenes that need a bake. It touches no Unity
    /// scene, so it can be tested without one.
    /// </summary>
    public static class RenderValidator
    {
        public static RenderReport Analyze(RenderSnapshot snapshot, RenderRules rules)
        {
            var findings = new List<RenderFinding>();
            CheckMaterials(snapshot, rules, findings);
            CheckRenderers(snapshot, rules, findings);
            CheckLights(snapshot, rules, findings);
            CheckScenes(snapshot, findings);

            findings.Sort(CompareFindings);
            return new RenderReport(findings, snapshot.Scenes.Count, snapshot.Materials.Count, snapshot.Renderers.Count, snapshot.Lights.Count);
        }

        private static void CheckMaterials(RenderSnapshot snapshot, RenderRules rules, List<RenderFinding> findings)
        {
            for (var i = 0; i < snapshot.Materials.Count; i++)
            {
                var material = snapshot.Materials[i];
                var where = string.IsNullOrEmpty(material.UsedBy) ? material.AssetPath : material.UsedBy;
                if (material.ShaderBroken)
                {
                    findings.Add(new RenderFinding(
                        RenderRule.BrokenShader,
                        RenderSeverity.Error,
                        "Material '" + material.Name + "' has a missing or broken shader and shows pink.",
                        where,
                        material.AssetPath));
                    continue;
                }

                if (rules.FlagBuiltInShaders && snapshot.PipelineIsUniversal && ShaderNames.IsBuiltInPipelineShader(material.ShaderName))
                {
                    findings.Add(new RenderFinding(
                        RenderRule.BuiltInShader,
                        RenderSeverity.Warning,
                        "Material '" + material.Name + "' uses the Built-in shader '" + material.ShaderName + "', which does not render correctly in URP.",
                        where,
                        material.AssetPath));
                }

                if (rules.FlagEmptyBaseMap && material.BaseMapEmpty)
                {
                    findings.Add(new RenderFinding(
                        RenderRule.EmptyBaseMap,
                        RenderSeverity.Info,
                        "Material '" + material.Name + "' has no Base Map texture.",
                        where,
                        material.AssetPath));
                }
            }
        }

        private static void CheckRenderers(RenderSnapshot snapshot, RenderRules rules, List<RenderFinding> findings)
        {
            for (var i = 0; i < snapshot.Renderers.Count; i++)
            {
                var renderer = snapshot.Renderers[i];
                if (renderer.EmptySlots > 0)
                {
                    findings.Add(new RenderFinding(
                        RenderRule.EmptyMaterialSlot,
                        RenderSeverity.Warning,
                        "'" + renderer.Path + "' has " + renderer.EmptySlots + " empty material slot(s) and will not draw them (or draw pink).",
                        renderer.SceneName,
                        string.Empty));
                }

                if (rules.FlagMissingLightmapUv && renderer.ReceivesLightmaps && renderer.MeshIsAsset && !renderer.MeshHasLightmapUv)
                {
                    findings.Add(new RenderFinding(
                        RenderRule.MissingLightmapUv,
                        RenderSeverity.Warning,
                        "'" + renderer.Path + "' is static for lighting but its mesh '" + renderer.MeshName + "' has no lightmap UVs. Turn on Generate Lightmap UVs in the model's import settings.",
                        renderer.SceneName,
                        string.Empty));
                }
            }
        }

        private static void CheckLights(RenderSnapshot snapshot, RenderRules rules, List<RenderFinding> findings)
        {
            var realtime = new Dictionary<string, int>(StringComparer.Ordinal);
            var shadowed = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i < snapshot.Lights.Count; i++)
            {
                var light = snapshot.Lights[i];
                if (light.Realtime && light.Type != LightType.Directional)
                {
                    Increment(realtime, light.SceneName);
                }

                if ((light.Realtime || light.Mixed) && light.CastsShadows)
                {
                    Increment(shadowed, light.SceneName);
                }
            }

            if (rules.MaxRealtimeLights > 0)
            {
                foreach (var pair in realtime)
                {
                    if (pair.Value > rules.MaxRealtimeLights)
                    {
                        findings.Add(new RenderFinding(
                            RenderRule.TooManyRealtimeLights,
                            RenderSeverity.Warning,
                            "Scene '" + pair.Key + "' has " + pair.Value + " realtime lights besides the sun (limit " + rules.MaxRealtimeLights + "). Bake the ones that do not move.",
                            pair.Key,
                            string.Empty));
                    }
                }
            }

            if (rules.MaxShadowedLights > 0)
            {
                foreach (var pair in shadowed)
                {
                    if (pair.Value > rules.MaxShadowedLights)
                    {
                        findings.Add(new RenderFinding(
                            RenderRule.TooManyShadowedLights,
                            RenderSeverity.Warning,
                            "Scene '" + pair.Key + "' has " + pair.Value + " lights casting realtime shadows (limit " + rules.MaxShadowedLights + ").",
                            pair.Key,
                            string.Empty));
                    }
                }
            }
        }

        private static void CheckScenes(RenderSnapshot snapshot, List<RenderFinding> findings)
        {
            var bakeable = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < snapshot.Lights.Count; i++)
            {
                if (snapshot.Lights[i].Baked || snapshot.Lights[i].Mixed)
                {
                    bakeable.Add(snapshot.Lights[i].SceneName);
                }
            }

            for (var i = 0; i < snapshot.Scenes.Count; i++)
            {
                var scene = snapshot.Scenes[i];
                if (bakeable.Contains(scene.Name) && !scene.HasLightingData)
                {
                    findings.Add(new RenderFinding(
                        RenderRule.BakeNeeded,
                        RenderSeverity.Warning,
                        "Scene '" + scene.Name + "' has baked or mixed lights but no baked lighting data. Bake it before a build.",
                        scene.Name,
                        string.Empty));
                }
            }

            if (snapshot.AmbientUsesSkybox && !snapshot.SkyboxAssigned && !string.IsNullOrEmpty(snapshot.ActiveSceneName))
            {
                findings.Add(new RenderFinding(
                    RenderRule.SkyboxMissing,
                    RenderSeverity.Warning,
                    "Scene '" + snapshot.ActiveSceneName + "' takes its ambient light from the skybox, but no skybox material is assigned.",
                    snapshot.ActiveSceneName,
                    string.Empty));
            }
        }

        private static void Increment(Dictionary<string, int> counts, string key)
        {
            counts.TryGetValue(key, out var value);
            counts[key] = value + 1;
        }

        private static int CompareFindings(RenderFinding a, RenderFinding b)
        {
            var bySeverity = a.Severity.CompareTo(b.Severity);
            if (bySeverity != 0)
            {
                return bySeverity;
            }

            var byRule = a.Rule.CompareTo(b.Rule);
            return byRule != 0 ? byRule : string.CompareOrdinal(a.Message, b.Message);
        }
    }
}
