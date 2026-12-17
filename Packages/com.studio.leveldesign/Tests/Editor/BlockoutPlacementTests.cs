using NUnit.Framework;
using Studio.Runtime.LevelDesign;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign.Tests
{
    public sealed class BlockoutPlacementTests
    {
        [Test]
        public void Snap_RoundsToTheNearestCell()
        {
            Assert.AreEqual(2f, BlockoutPlacer.Snap(1.6f, 1f), 0.0001f);
            Assert.AreEqual(1.5f, BlockoutPlacer.Snap(1.4f, 0.5f), 0.0001f);
            Assert.AreEqual(-1f, BlockoutPlacer.Snap(-0.7f, 1f), 0.0001f);
        }

        [Test]
        public void Snap_WithoutAGridLeavesTheValue()
        {
            Assert.AreEqual(1.37f, BlockoutPlacer.Snap(1.37f, 0f), 0.0001f);
        }

        [Test]
        public void SnapAxis_KeepsThinSizes()
        {
            Assert.AreEqual(0.2f, BlockoutSceneTools.SnapAxis(0.2f, 1f), 0.0001f);
        }

        [Test]
        public void SnapAxis_NeverReturnsLessThanOneCell()
        {
            Assert.AreEqual(1f, BlockoutSceneTools.SnapAxis(0.6f, 1f), 0.0001f);
            Assert.AreEqual(3f, BlockoutSceneTools.SnapAxis(2.7f, 1f), 0.0001f);
        }

        [Test]
        public void Presets_HaveUniqueNamesAndRealSizes()
        {
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (var preset in BlockoutPresets.All)
            {
                Assert.IsTrue(names.Add(preset.Name), $"Duplicated preset '{preset.Name}'.");
                Assert.Greater(preset.Size.x, 0f, preset.Name);
                Assert.Greater(preset.Size.y, 0f, preset.Name);
                Assert.Greater(preset.Size.z, 0f, preset.Name);
            }
        }

        [Test]
        public void Presets_AllBuildSolidMeshes()
        {
            foreach (var preset in BlockoutPresets.All)
            {
                var parameters = new BlockoutMeshParameters(
                    preset.Shape, preset.Size, preset.Steps, 24, preset.OpeningWidth, preset.OpeningHeight, preset.OpeningSill);

                Assert.Greater(BlockoutMeshBuilder.Build(parameters).SignedVolume(), 0f, preset.Name);
            }
        }

        [Test]
        public void DefaultPresets_PassTheDefaultPlayerMeasures()
        {
            var metrics = new BlockoutMetricsData();
            foreach (var preset in BlockoutPresets.All)
            {
                var parameters = new BlockoutMeshParameters(
                    preset.Shape, preset.Size, preset.Steps, 24, preset.OpeningWidth, preset.OpeningHeight, preset.OpeningSill);

                foreach (var finding in BlockoutMetricsCheck.Evaluate(parameters, preset.Role, metrics))
                {
                    Assert.AreNotEqual(BlockoutFindingSeverity.Warning, finding.Severity, $"{preset.Name}: {finding.Message}");
                }
            }
        }

        [Test]
        public void Settings_GiveSeeThroughColoursToVolumes()
        {
            var settings = BlockoutSettings.instance;

            Assert.Less(settings.GetRoleColor(BlockoutRole.Zone).a, 1f);
            Assert.Less(settings.GetRoleColor(BlockoutRole.Trigger).a, 1f);
            Assert.AreEqual(1f, settings.GetRoleColor(BlockoutRole.Wall).a);
        }
    }
}
