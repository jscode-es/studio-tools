using NUnit.Framework;
using Studio.Runtime.LevelDesign;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign.Tests
{
    public sealed class BlockoutFitTests
    {
        private static void AssertVector(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, 0.0001f);
            Assert.AreEqual(expected.y, actual.y, 0.0001f);
            Assert.AreEqual(expected.z, actual.z, 0.0001f);
        }

        [Test]
        public void KeepSize_DoesNotScale()
        {
            AssertVector(Vector3.one, BlockoutFit.Scale(BlockoutFitMode.KeepSize, new Vector3(4f, 3f, 1f), new Vector3(2f, 2f, 2f)));
        }

        [Test]
        public void FitUniform_UsesTheTightestAxisAndKeepsProportions()
        {
            var scale = BlockoutFit.Scale(BlockoutFitMode.FitUniform, new Vector3(4f, 3f, 1f), new Vector3(2f, 2f, 2f));

            AssertVector(new Vector3(0.5f, 0.5f, 0.5f), scale);
        }

        [Test]
        public void Stretch_MatchesEachAxis()
        {
            var scale = BlockoutFit.Scale(BlockoutFitMode.Stretch, new Vector3(4f, 3f, 1f), new Vector3(2f, 1.5f, 2f));

            AssertVector(new Vector3(2f, 2f, 0.5f), scale);
        }

        [Test]
        public void FlatArt_DoesNotDivideByZero()
        {
            var uniform = BlockoutFit.Scale(BlockoutFitMode.FitUniform, new Vector3(4f, 3f, 1f), new Vector3(2f, 0f, 2f));
            var stretch = BlockoutFit.Scale(BlockoutFitMode.Stretch, new Vector3(4f, 3f, 1f), new Vector3(2f, 0f, 2f));

            AssertVector(new Vector3(0.5f, 0.5f, 0.5f), uniform);
            AssertVector(new Vector3(2f, 1f, 0.5f), stretch);
        }

        [Test]
        public void ArtWithoutSize_KeepsItsScale()
        {
            AssertVector(Vector3.one, BlockoutFit.Scale(BlockoutFitMode.FitUniform, new Vector3(4f, 3f, 1f), Vector3.zero));
        }
    }
}
