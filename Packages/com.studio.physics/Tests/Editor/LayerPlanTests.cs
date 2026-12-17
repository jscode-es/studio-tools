using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.PhysicsTools.Tests
{
    public sealed class LayerPlanTests
    {
        private static string[] NoNames()
        {
            return new string[CollisionMatrix.LayerCount];
        }

        private static LayerPlan Build(string[] current, LayerPresetData preset, CollisionMatrix matrix = null)
        {
            return LayerPlan.Build(current, matrix ?? CollisionMatrix.AllCollide(), preset);
        }

        [Test]
        public void EmptyPreset_HasNoChanges()
        {
            var plan = Build(NoNames(), new LayerPresetData());

            Assert.IsFalse(plan.HasChanges);
            Assert.IsFalse(plan.CanApply);
            Assert.AreEqual(0, plan.Errors.Count);
        }

        [Test]
        public void NamingAnEmptyLayer_IsAnAddWithoutWarnings()
        {
            var preset = new LayerPresetData();
            preset.Names[8] = "Player";

            var plan = Build(NoNames(), preset);

            Assert.AreEqual(1, plan.Layers.Count);
            Assert.AreEqual(LayerChangeKind.Add, plan.Layers[0].Kind);
            Assert.AreEqual("Player", plan.Layers[0].To);
            Assert.AreEqual(0, plan.Warnings.Count);
            Assert.IsTrue(plan.CanApply);
        }

        [Test]
        public void ChangingAName_IsARenameWithAWarning()
        {
            var current = NoNames();
            current[8] = "Hero";
            var preset = new LayerPresetData();
            preset.Names[8] = "Player";

            var plan = Build(current, preset);

            Assert.AreEqual(LayerChangeKind.Rename, plan.Layers[0].Kind);
            Assert.AreEqual("Hero", plan.Layers[0].From);
            Assert.AreEqual(1, plan.Warnings.Count);
        }

        [Test]
        public void AnEmptyName_ClearsTheLayerWithAWarning()
        {
            var current = NoNames();
            current[9] = "Enemy";
            var preset = new LayerPresetData();
            preset.Names[9] = string.Empty;

            var plan = Build(current, preset);

            Assert.AreEqual(LayerChangeKind.Clear, plan.Layers[0].Kind);
            Assert.AreEqual(1, plan.Warnings.Count);
        }

        [Test]
        public void ANameThatAlreadyMatches_IsNotAChange()
        {
            var current = NoNames();
            current[8] = "Player";
            var preset = new LayerPresetData();
            preset.Names[8] = "Player";

            Assert.IsFalse(Build(current, preset).HasChanges);
        }

        [Test]
        public void UnityLayers_AreIgnoredWithAWarning()
        {
            var current = NoNames();
            current[0] = "Default";
            var preset = new LayerPresetData();
            preset.Names[0] = "Something";

            var plan = Build(current, preset);

            Assert.AreEqual(0, plan.Layers.Count);
            Assert.AreEqual(1, plan.Warnings.Count);
        }

        [Test]
        public void ANameOfOnlySpaces_IsAnError()
        {
            var preset = new LayerPresetData();
            preset.Names[8] = "   ";

            var plan = Build(NoNames(), preset);

            Assert.AreEqual(1, plan.Errors.Count);
            Assert.IsFalse(plan.CanApply);
        }

        [Test]
        public void TheSameNameOnTwoLayers_IsAnError()
        {
            var preset = new LayerPresetData();
            preset.Names[8] = "Player";
            preset.Names[9] = "Player";

            var plan = Build(NoNames(), preset);

            Assert.AreEqual(1, plan.Errors.Count);
            StringAssert.Contains("8", plan.Errors[0]);
            StringAssert.Contains("9", plan.Errors[0]);
        }

        [Test]
        public void ANameAlreadyUsedByAnUntouchedLayer_IsAnError()
        {
            var current = NoNames();
            current[20] = "Player";
            var preset = new LayerPresetData();
            preset.Names[8] = "Player";

            Assert.AreEqual(1, Build(current, preset).Errors.Count);
        }

        [Test]
        public void SwappingTwoNames_IsNotADuplicate()
        {
            var current = NoNames();
            current[8] = "A";
            current[9] = "B";
            var preset = new LayerPresetData();
            preset.Names[8] = "B";
            preset.Names[9] = "A";

            var plan = Build(current, preset);

            Assert.AreEqual(0, plan.Errors.Count);
            Assert.AreEqual(2, plan.Layers.Count);
        }

        [Test]
        public void ChangedPairs_AreListedWithAWarning()
        {
            var preset = new LayerPresetData();
            preset.Matrix.Set(8, 9, false);

            var plan = Build(NoNames(), preset);

            Assert.AreEqual(1, plan.Matrix.Count);
            Assert.AreEqual(1, plan.Warnings.Count(w => w.Contains("collision pair")));
            Assert.IsTrue(plan.CanApply);
        }

        [Test]
        public void Describe_TruncatesLongPairLists()
        {
            var preset = new LayerPresetData();
            preset.Matrix.Set(8, 9, false);
            preset.Matrix.Set(8, 10, false);
            preset.Matrix.Set(8, 11, false);

            var text = Build(NoNames(), preset).Describe(i => "L" + i, 2);

            StringAssert.Contains("ignore:  L8 / L9", text);
            StringAssert.Contains("ignore:  L8 / L10", text);
            StringAssert.DoesNotContain("L8 / L11", text);
            StringAssert.Contains("and 1 more pair(s)", text);
        }

        [Test]
        public void Describe_ShowsLayerChangesFirst()
        {
            var preset = new LayerPresetData();
            preset.Names[8] = "Player";

            var text = Build(NoNames(), preset).Describe(i => "L" + i, 5);

            StringAssert.StartsWith("+ Layer 8", text);
        }
    }
}
