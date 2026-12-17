using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Studio.Editor.Modules.LightingRendering.Tests
{
    public sealed class RenderValidatorTests
    {
        private static RenderSnapshot Snapshot(bool universal = true)
        {
            var snapshot = new RenderSnapshot { PipelineIsUniversal = universal, ActiveSceneName = "Level" };
            snapshot.Scenes.Add(new SceneInfo { Name = "Level", HasLightingData = true });
            return snapshot;
        }

        private static RenderReport Run(RenderSnapshot snapshot, RenderRules rules = null)
        {
            return RenderValidator.Analyze(snapshot, rules ?? RenderRules.Default());
        }

        private static int Count(RenderReport report, RenderRule rule)
        {
            return report.Findings.Count(f => f.Rule == rule);
        }

        [Test]
        public void BrokenShader_IsAnError()
        {
            var snapshot = Snapshot();
            snapshot.Materials.Add(new MaterialInfo { Name = "Rock", ShaderBroken = true, ShaderName = "Hidden/InternalErrorShader" });

            var report = Run(snapshot);

            Assert.AreEqual(1, Count(report, RenderRule.BrokenShader));
            Assert.AreEqual(1, report.Count(RenderSeverity.Error));
        }

        [Test]
        public void BuiltInShader_IsFlaggedUnderUrp()
        {
            var snapshot = Snapshot();
            snapshot.Materials.Add(new MaterialInfo { Name = "Old", ShaderName = "Standard" });

            Assert.AreEqual(1, Count(Run(snapshot), RenderRule.BuiltInShader));
        }

        [Test]
        public void BuiltInShader_IsIgnoredWithoutUrpOrWhenTurnedOff()
        {
            var builtIn = Snapshot(false);
            builtIn.Materials.Add(new MaterialInfo { Name = "Old", ShaderName = "Standard" });
            var urp = Snapshot();
            urp.Materials.Add(new MaterialInfo { Name = "Old", ShaderName = "Standard" });
            var off = new RenderRules(8, 4, false, false, true);

            Assert.AreEqual(0, Count(Run(builtIn), RenderRule.BuiltInShader));
            Assert.AreEqual(0, Count(Run(urp, off), RenderRule.BuiltInShader));
        }

        [Test]
        public void UniversalShader_IsNotFlagged()
        {
            var snapshot = Snapshot();
            snapshot.Materials.Add(new MaterialInfo { Name = "Lit", ShaderName = "Universal Render Pipeline/Lit" });

            Assert.AreEqual(0, Run(snapshot).Findings.Count);
        }

        [Test]
        public void EmptyBaseMap_IsOnlyReportedWhenAsked()
        {
            var snapshot = Snapshot();
            snapshot.Materials.Add(new MaterialInfo { Name = "Plain", ShaderName = "Universal Render Pipeline/Lit", BaseMapEmpty = true });

            Assert.AreEqual(0, Count(Run(snapshot), RenderRule.EmptyBaseMap));
            Assert.AreEqual(1, Count(Run(snapshot, new RenderRules(8, 4, true, true, true)), RenderRule.EmptyBaseMap));
        }

        [Test]
        public void EmptyMaterialSlot_IsAWarning()
        {
            var snapshot = Snapshot();
            snapshot.Renderers.Add(new RendererInfo { Path = "Props/Crate", SceneName = "Level", EmptySlots = 2 });

            var report = Run(snapshot);

            Assert.AreEqual(1, Count(report, RenderRule.EmptyMaterialSlot));
            Assert.AreEqual(1, report.Count(RenderSeverity.Warning));
        }

        [Test]
        public void MissingLightmapUv_NeedsAStaticMeshAssetWithoutTheSecondUv()
        {
            var snapshot = Snapshot();
            snapshot.Renderers.Add(new RendererInfo { Path = "A", SceneName = "Level", ReceivesLightmaps = true, MeshIsAsset = true, MeshHasLightmapUv = false });
            snapshot.Renderers.Add(new RendererInfo { Path = "B", SceneName = "Level", ReceivesLightmaps = true, MeshIsAsset = true, MeshHasLightmapUv = true });
            snapshot.Renderers.Add(new RendererInfo { Path = "C", SceneName = "Level", ReceivesLightmaps = false, MeshIsAsset = true, MeshHasLightmapUv = false });
            snapshot.Renderers.Add(new RendererInfo { Path = "D", SceneName = "Level", ReceivesLightmaps = true, MeshIsAsset = false, MeshHasLightmapUv = false });

            var report = Run(snapshot);

            Assert.AreEqual(1, Count(report, RenderRule.MissingLightmapUv));
            Assert.IsTrue(report.Findings.Single(f => f.Rule == RenderRule.MissingLightmapUv).Message.Contains("'A'"));
        }

        [Test]
        public void RealtimeLights_TheSunDoesNotCountAndTheLimitIsExclusive()
        {
            var snapshot = Snapshot();
            snapshot.Lights.Add(new LightInfo { SceneName = "Level", Type = LightType.Directional, Realtime = true });
            for (var i = 0; i < 3; i++)
            {
                snapshot.Lights.Add(new LightInfo { SceneName = "Level", Type = LightType.Point, Realtime = true });
            }

            var rules = new RenderRules(3, 0, true, false, true);
            Assert.AreEqual(0, Count(Run(snapshot, rules), RenderRule.TooManyRealtimeLights));

            snapshot.Lights.Add(new LightInfo { SceneName = "Level", Type = LightType.Spot, Realtime = true });
            Assert.AreEqual(1, Count(Run(snapshot, rules), RenderRule.TooManyRealtimeLights));
        }

        [Test]
        public void ShadowedLights_CountRealtimeAndMixedButNotBaked()
        {
            var snapshot = Snapshot();
            snapshot.Lights.Add(new LightInfo { SceneName = "Level", Type = LightType.Point, Realtime = true, CastsShadows = true });
            snapshot.Lights.Add(new LightInfo { SceneName = "Level", Type = LightType.Point, Mixed = true, CastsShadows = true });
            snapshot.Lights.Add(new LightInfo { SceneName = "Level", Type = LightType.Point, Baked = true, CastsShadows = true });

            Assert.AreEqual(1, Count(Run(snapshot, new RenderRules(0, 1, true, false, true)), RenderRule.TooManyShadowedLights));
            Assert.AreEqual(0, Count(Run(snapshot, new RenderRules(0, 2, true, false, true)), RenderRule.TooManyShadowedLights));
        }

        [Test]
        public void BakeNeeded_WhenBakedLightsHaveNoLightingData()
        {
            var snapshot = Snapshot();
            snapshot.Scenes[0].HasLightingData = false;
            snapshot.Lights.Add(new LightInfo { SceneName = "Level", Type = LightType.Point, Baked = true });

            Assert.AreEqual(1, Count(Run(snapshot), RenderRule.BakeNeeded));
        }

        [Test]
        public void BakeNeeded_NotWhenTheSceneHasOnlyRealtimeLights()
        {
            var snapshot = Snapshot();
            snapshot.Scenes[0].HasLightingData = false;
            snapshot.Lights.Add(new LightInfo { SceneName = "Level", Type = LightType.Point, Realtime = true });

            Assert.AreEqual(0, Count(Run(snapshot), RenderRule.BakeNeeded));
        }

        [Test]
        public void SkyboxMissing_WhenAmbientNeedsASkybox()
        {
            var snapshot = Snapshot();
            snapshot.AmbientUsesSkybox = true;
            snapshot.SkyboxAssigned = false;

            Assert.AreEqual(1, Count(Run(snapshot), RenderRule.SkyboxMissing));

            snapshot.AmbientUsesSkybox = false;
            Assert.AreEqual(0, Count(Run(snapshot), RenderRule.SkyboxMissing));
        }

        [Test]
        public void Findings_AreSortedErrorsFirst()
        {
            var snapshot = Snapshot();
            snapshot.Renderers.Add(new RendererInfo { Path = "Props/Crate", SceneName = "Level", EmptySlots = 1 });
            snapshot.Materials.Add(new MaterialInfo { Name = "Rock", ShaderBroken = true });

            var report = Run(snapshot);

            Assert.AreEqual(RenderSeverity.Error, report.Findings[0].Severity);
            Assert.AreEqual(RenderSeverity.Warning, report.Findings[1].Severity);
        }

        [Test]
        public void Summary_CountsWhatWasChecked()
        {
            var snapshot = Snapshot();
            snapshot.Materials.Add(new MaterialInfo { Name = "Lit", ShaderName = "Universal Render Pipeline/Lit" });

            StringAssert.Contains("1 scene(s)", Run(snapshot).Summary());
            StringAssert.Contains("1 material(s)", Run(snapshot).Summary());
        }

        [TestCase("Standard", true)]
        [TestCase("Standard (Specular setup)", true)]
        [TestCase("Legacy Shaders/Diffuse", true)]
        [TestCase("Mobile/Diffuse", true)]
        [TestCase("Particles/Standard Unlit", true)]
        [TestCase("Universal Render Pipeline/Lit", false)]
        [TestCase("Shader Graphs/Water", false)]
        [TestCase("Sprites/Default", false)]
        [TestCase("", false)]
        public void IsBuiltInPipelineShader_RecognisesTheBuiltInFamilies(string name, bool expected)
        {
            Assert.AreEqual(expected, ShaderNames.IsBuiltInPipelineShader(name));
        }
    }
}
