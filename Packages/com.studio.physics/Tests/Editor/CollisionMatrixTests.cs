using System;
using NUnit.Framework;

namespace Studio.Editor.Modules.PhysicsTools.Tests
{
    public sealed class CollisionMatrixTests
    {
        [Test]
        public void AllCollide_EveryPairCollides()
        {
            var matrix = CollisionMatrix.AllCollide();

            for (var a = 0; a < CollisionMatrix.LayerCount; a++)
            {
                for (var b = 0; b < CollisionMatrix.LayerCount; b++)
                {
                    Assert.IsTrue(matrix.Collides(a, b));
                }
            }
        }

        [Test]
        public void Set_IsSymmetric()
        {
            var matrix = CollisionMatrix.AllCollide();

            matrix.Set(3, 9, false);

            Assert.IsFalse(matrix.Collides(3, 9));
            Assert.IsFalse(matrix.Collides(9, 3));
            Assert.IsTrue(matrix.Collides(3, 3));
            Assert.IsTrue(matrix.Collides(9, 9));
        }

        [Test]
        public void Set_True_RestoresThePair()
        {
            var matrix = CollisionMatrix.AllCollide();
            matrix.Set(1, 2, false);

            matrix.Set(2, 1, true);

            Assert.IsTrue(matrix.Collides(1, 2));
            Assert.IsTrue(matrix.Collides(2, 1));
        }

        [Test]
        public void Set_WithALayerOutOfRange_Throws()
        {
            var matrix = CollisionMatrix.AllCollide();

            Assert.Throws<ArgumentOutOfRangeException>(() => matrix.Set(-1, 0, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => matrix.Set(0, 32, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => matrix.Collides(32, 0));
        }

        [Test]
        public void FromRows_Null_MeansEverythingCollides()
        {
            var matrix = CollisionMatrix.FromRows(null);

            Assert.IsTrue(matrix.Collides(0, 31));
        }

        [Test]
        public void FromRows_ARowThatDisagreesWinsAsIgnore()
        {
            var rows = CollisionMatrix.AllCollide().ToRows();
            rows[4] &= ~(1u << 6);

            var matrix = CollisionMatrix.FromRows(rows);

            Assert.IsFalse(matrix.Collides(4, 6));
            Assert.IsFalse(matrix.Collides(6, 4));
            Assert.IsTrue(matrix.Collides(4, 5));
        }

        [Test]
        public void FromRows_MissingRowsCollide()
        {
            var matrix = CollisionMatrix.FromRows(new uint[] { uint.MaxValue });

            Assert.IsTrue(matrix.Collides(10, 20));
        }

        [Test]
        public void ToRows_RoundTrips()
        {
            var matrix = CollisionMatrix.AllCollide();
            matrix.Set(8, 9, false);
            matrix.Set(12, 12, false);

            var copy = CollisionMatrix.FromRows(matrix.ToRows());

            Assert.IsFalse(copy.Collides(8, 9));
            Assert.IsFalse(copy.Collides(12, 12));
            Assert.IsTrue(copy.Collides(8, 8));
        }

        [Test]
        public void Clone_IsIndependent()
        {
            var original = CollisionMatrix.AllCollide();
            var copy = original.Clone();

            copy.Set(2, 3, false);

            Assert.IsTrue(original.Collides(2, 3));
            Assert.IsFalse(copy.Collides(2, 3));
        }

        [Test]
        public void Diff_ListsEachPairOnceWithTheFirstLayerNotAboveTheSecond()
        {
            var from = CollisionMatrix.AllCollide();
            var to = CollisionMatrix.AllCollide();
            to.Set(9, 8, false);
            to.Set(10, 10, false);

            var changes = CollisionMatrix.Diff(from, to);

            Assert.AreEqual(2, changes.Count);
            Assert.AreEqual(8, changes[0].A);
            Assert.AreEqual(9, changes[0].B);
            Assert.IsFalse(changes[0].Collide);
            Assert.AreEqual(10, changes[1].A);
            Assert.AreEqual(10, changes[1].B);
        }

        [Test]
        public void Diff_OfEqualMatrices_IsEmpty()
        {
            Assert.AreEqual(0, CollisionMatrix.Diff(CollisionMatrix.AllCollide(), CollisionMatrix.AllCollide()).Count);
        }
    }
}
