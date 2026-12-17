using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.PhysicsTools.Tests
{
    public sealed class StarterLayersTests
    {
        [Test]
        public void NamesLayers8To15_AndLeavesTheRestAlone()
        {
            var data = StarterLayers.Create();

            for (var i = 0; i < CollisionMatrix.LayerCount; i++)
            {
                if (i >= 8 && i <= 15)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(data.Names[i]), "Layer " + i);
                }
                else
                {
                    Assert.IsNull(data.Names[i], "Layer " + i);
                }
            }
        }

        [Test]
        public void NamesAreUnique()
        {
            var names = StarterLayers.Create().Names.Where(n => n != null).ToList();

            Assert.AreEqual(names.Count, names.Distinct().Count());
        }

        [Test]
        public void IgnoresTheExpectedPairs()
        {
            var matrix = StarterLayers.Create().Matrix;

            Assert.IsFalse(matrix.Collides(StarterLayers.Projectile, StarterLayers.Projectile));
            Assert.IsFalse(matrix.Collides(StarterLayers.Pickup, StarterLayers.Enemy));
            Assert.IsFalse(matrix.Collides(StarterLayers.Trigger, StarterLayers.Environment));
        }

        [Test]
        public void KeepsThePairsThatMatter()
        {
            var matrix = StarterLayers.Create().Matrix;

            Assert.IsTrue(matrix.Collides(StarterLayers.Player, StarterLayers.Environment));
            Assert.IsTrue(matrix.Collides(StarterLayers.Projectile, StarterLayers.Enemy));
            Assert.IsTrue(matrix.Collides(StarterLayers.Player, StarterLayers.Pickup));
        }

        [Test]
        public void ChangesExactlyNineIgnoredPairs()
        {
            var changes = CollisionMatrix.Diff(CollisionMatrix.AllCollide(), StarterLayers.Create().Matrix);

            Assert.AreEqual(9, changes.Count);
            Assert.IsTrue(changes.All(c => !c.Collide));
        }

        [Test]
        public void ApplyingToAnEmptyProject_CanBeApplied()
        {
            var plan = LayerPlan.Build(new string[CollisionMatrix.LayerCount], CollisionMatrix.AllCollide(), StarterLayers.Create());

            Assert.AreEqual(8, plan.Layers.Count);
            Assert.AreEqual(0, plan.Errors.Count);
            Assert.IsTrue(plan.CanApply);
        }
    }
}
