using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.PhysicsTools.Tests
{
    public sealed class PhysicsMaterialPresetsTests
    {
        [Test]
        public void HasTheExpectedSurfaces()
        {
            var names = PhysicsMaterialPresets.All.Select(p => p.Name).ToList();

            CollectionAssert.IsSubsetOf(new[] { "Ice", "Rubber", "Metal", "Wood", "Concrete", "Mud", "Frictionless" }, names);
        }

        [Test]
        public void NamesAreUnique()
        {
            var names = PhysicsMaterialPresets.All.Select(p => p.Name).ToList();

            Assert.AreEqual(names.Count, names.Distinct().Count());
        }

        [Test]
        public void ValuesAreInRange()
        {
            foreach (var preset in PhysicsMaterialPresets.All)
            {
                Assert.GreaterOrEqual(preset.DynamicFriction, 0f, preset.Name);
                Assert.GreaterOrEqual(preset.StaticFriction, 0f, preset.Name);
                Assert.GreaterOrEqual(preset.Bounciness, 0f, preset.Name);
                Assert.LessOrEqual(preset.Bounciness, 1f, preset.Name);
                Assert.IsFalse(string.IsNullOrEmpty(preset.Description), preset.Name);
            }
        }

        [Test]
        public void StaticFrictionIsNeverBelowDynamicFriction()
        {
            foreach (var preset in PhysicsMaterialPresets.All)
            {
                Assert.GreaterOrEqual(preset.StaticFriction, preset.DynamicFriction, preset.Name);
            }
        }

        [Test]
        public void Find_IgnoresCase_AndReturnsNullWhenMissing()
        {
            Assert.IsNotNull(PhysicsMaterialPresets.Find("ice"));
            Assert.AreEqual("Ice", PhysicsMaterialPresets.Find("ICE").Name);
            Assert.IsNull(PhysicsMaterialPresets.Find("Lava"));
        }

        [Test]
        public void IceIsMoreSlipperyThanRubber_AndFrictionlessHasNone()
        {
            Assert.Less(PhysicsMaterialPresets.Find("Ice").DynamicFriction, PhysicsMaterialPresets.Find("Rubber").DynamicFriction);
            Assert.AreEqual(0f, PhysicsMaterialPresets.Find("Frictionless").DynamicFriction);
        }
    }
}
