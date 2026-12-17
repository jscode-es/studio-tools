using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign.Tests
{
    public sealed class PathSamplerTests
    {
        private static void AssertNear(Vector3 expected, Vector3 actual, float tolerance = 0.001f)
        {
            Assert.AreEqual(0f, Vector3.Distance(expected, actual), tolerance, "Expected " + expected + " but was " + actual);
        }

        [Test]
        public void Length_AddsTheSegments()
        {
            var points = new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f), new Vector3(4f, 0f, 3f) };

            Assert.AreEqual(7f, PathSampler.Length(points, false), 0.001f);
            Assert.AreEqual(12f, PathSampler.Length(points, true), 0.001f);
        }

        [Test]
        public void Length_OfFewerThanTwoPointsIsZero()
        {
            Assert.AreEqual(0f, PathSampler.Length(null, false));
            Assert.AreEqual(0f, PathSampler.Length(new List<Vector3> { Vector3.zero }, true));
        }

        [Test]
        public void Sample_OnAStraightLine_IsEvenlySpacedAndIncludesTheEnd()
        {
            var points = new List<Vector3> { Vector3.zero, new Vector3(10f, 0f, 0f) };

            var samples = PathSampler.Sample(points, false, 2f);

            Assert.AreEqual(6, samples.Count);
            AssertNear(new Vector3(4f, 0f, 0f), samples[2].Position);
            AssertNear(Vector3.right, samples[2].Tangent);
            Assert.AreEqual(10f, samples[5].Distance, 0.001f);
        }

        [Test]
        public void Sample_StartOffsetSkipsTheBeginning()
        {
            var points = new List<Vector3> { Vector3.zero, new Vector3(10f, 0f, 0f) };

            var samples = PathSampler.Sample(points, false, 5f, 1f);

            Assert.AreEqual(2, samples.Count);
            AssertNear(new Vector3(1f, 0f, 0f), samples[0].Position);
            AssertNear(new Vector3(6f, 0f, 0f), samples[1].Position);
        }

        [Test]
        public void Sample_FollowsACorner()
        {
            var points = new List<Vector3> { Vector3.zero, new Vector3(4f, 0f, 0f), new Vector3(4f, 0f, 4f) };

            var samples = PathSampler.Sample(points, false, 2f);

            Assert.AreEqual(5, samples.Count);
            AssertNear(new Vector3(4f, 0f, 2f), samples[3].Position);
            AssertNear(Vector3.forward, samples[3].Tangent);
            AssertNear(new Vector3(4f, 0f, 4f), samples[4].Position);
        }

        [Test]
        public void Sample_OfAClosedLoop_DoesNotRepeatTheStart()
        {
            var points = new List<Vector3>
            {
                new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f), new Vector3(4f, 0f, 4f), new Vector3(0f, 0f, 4f),
            };

            var samples = PathSampler.Sample(points, true, 4f);

            Assert.AreEqual(4, samples.Count);
            AssertNear(new Vector3(0f, 0f, 4f), samples[3].Position);
        }

        [Test]
        public void Sample_OfAClosedLoopUsesTheClosingSegment()
        {
            var points = new List<Vector3>
            {
                new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f), new Vector3(4f, 0f, 4f), new Vector3(0f, 0f, 4f),
            };

            var samples = PathSampler.Sample(points, true, 2f);

            Assert.AreEqual(8, samples.Count);
            AssertNear(new Vector3(0f, 0f, 2f), samples[7].Position);
        }

        [Test]
        public void Sample_SkipsSegmentsWithoutLength()
        {
            var points = new List<Vector3> { Vector3.zero, Vector3.zero, new Vector3(4f, 0f, 0f) };

            var samples = PathSampler.Sample(points, false, 2f);

            Assert.AreEqual(3, samples.Count);
            AssertNear(new Vector3(2f, 0f, 0f), samples[1].Position);
        }

        [Test]
        public void Sample_GivesNothingForAnEmptyOrFlatPath()
        {
            Assert.AreEqual(0, PathSampler.Sample(null, false, 1f).Count);
            Assert.AreEqual(0, PathSampler.Sample(new List<Vector3> { Vector3.zero }, false, 1f).Count);
            Assert.AreEqual(0, PathSampler.Sample(new List<Vector3> { Vector3.one, Vector3.one }, false, 1f).Count);
        }

        [Test]
        public void Sample_NeverGoesBelowTheMinimumSpacing()
        {
            var points = new List<Vector3> { Vector3.zero, new Vector3(1f, 0f, 0f) };

            var samples = PathSampler.Sample(points, false, 0.0001f);

            Assert.AreEqual(11, samples.Count);
        }

        [Test]
        public void Sample_StopsAtTheLimit()
        {
            var points = new List<Vector3> { Vector3.zero, new Vector3(100000f, 0f, 0f) };

            var samples = PathSampler.Sample(points, false, PathSampler.MinSpacing);

            Assert.AreEqual(PathSampler.MaxSamples, samples.Count);
        }

        [Test]
        public void Sample_StartingPastTheEndGivesNothing()
        {
            var points = new List<Vector3> { Vector3.zero, new Vector3(3f, 0f, 0f) };

            Assert.AreEqual(0, PathSampler.Sample(points, false, 1f, 10f).Count);
        }
    }

    public sealed class PathPlacementMathTests
    {
        private static PathSample East(Vector3 position)
        {
            return new PathSample(position, Vector3.right, 0f);
        }

        [Test]
        public void Right_IsToTheRightOfThePathSeenFromAbove()
        {
            var right = PathPlacementMath.Right(Vector3.right, Vector3.up);

            Assert.AreEqual(0f, Vector3.Distance(Vector3.back, right), 0.001f);
        }

        [Test]
        public void Right_OfAVerticalPathIsTheWorldRight()
        {
            Assert.AreEqual(Vector3.right, PathPlacementMath.Right(Vector3.up, Vector3.up));
        }

        [Test]
        public void Offset_MovesToTheSide()
        {
            var moved = PathPlacementMath.Offset(East(new Vector3(5f, 1f, 0f)), Vector3.up, 2f, 0f, null);

            Assert.AreEqual(0f, Vector3.Distance(new Vector3(5f, 1f, -2f), moved), 0.001f);
        }

        [Test]
        public void Offset_NegativeGoesToTheLeft()
        {
            var moved = PathPlacementMath.Offset(East(Vector3.zero), Vector3.up, -1.5f, 0f, null);

            Assert.AreEqual(1.5f, moved.z, 0.001f);
        }

        [Test]
        public void Offset_JitterStaysWithinItsRange()
        {
            var random = new System.Random(7);
            for (var i = 0; i < 200; i++)
            {
                var moved = PathPlacementMath.Offset(East(Vector3.zero), Vector3.up, 0f, 0.5f, random);

                Assert.LessOrEqual(Mathf.Abs(moved.z), 0.5001f);
            }
        }

        [Test]
        public void Offset_WithoutARandomSourceIgnoresTheJitter()
        {
            var moved = PathPlacementMath.Offset(East(Vector3.zero), Vector3.up, 1f, 3f, null);

            Assert.AreEqual(-1f, moved.z, 0.001f);
        }

        [Test]
        public void Facing_PointsForwardAlongThePath()
        {
            var rotation = PathPlacementMath.Facing(Vector3.right, Vector3.up, 0f);

            Assert.AreEqual(0f, Vector3.Distance(Vector3.right, rotation * Vector3.forward), 0.001f);
            Assert.AreEqual(0f, Vector3.Distance(Vector3.up, rotation * Vector3.up), 0.001f);
        }

        [Test]
        public void Facing_StandsOnTheSurfaceNormal()
        {
            var normal = new Vector3(0f, 1f, 1f).normalized;

            var rotation = PathPlacementMath.Facing(Vector3.right, normal, 0f);

            Assert.AreEqual(0f, Vector3.Distance(normal, rotation * Vector3.up), 0.001f);
        }

        [Test]
        public void Facing_SurvivesAPathPointingAlongTheNormal()
        {
            var rotation = PathPlacementMath.Facing(Vector3.up, Vector3.up, 0f);

            Assert.IsFalse(float.IsNaN(rotation.x));
            Assert.AreEqual(0f, Vector3.Distance(Vector3.up, rotation * Vector3.up), 0.001f);
        }
    }

    public sealed class PrefabPathSourceTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                Object.DestroyImmediate(_root);
            }
        }

        private void MakePath(int children)
        {
            _root = new GameObject("TestPath");
            for (var i = 0; i < children; i++)
            {
                var child = new GameObject("P" + i);
                child.transform.SetParent(_root.transform, false);
                child.transform.position = new Vector3(i * 3f, 0f, 0f);
            }
        }

        [Test]
        public void ChildrenFormTheLineInOrder()
        {
            MakePath(3);

            var found = PrefabPathSource.TryRead(_root, false, out var points, out var closed, out var description);

            Assert.IsTrue(found);
            Assert.AreEqual(3, points.Count);
            Assert.AreEqual(6f, points[2].x, 0.001f);
            Assert.IsFalse(closed);
            StringAssert.Contains("3 points", description);
        }

        [Test]
        public void ChildrenCanCloseTheLoop()
        {
            MakePath(4);

            PrefabPathSource.TryRead(_root, true, out _, out var closed, out _);

            Assert.IsTrue(closed);
        }

        [Test]
        public void TwoPointsAreNeverClosed()
        {
            MakePath(2);

            PrefabPathSource.TryRead(_root, true, out _, out var closed, out _);

            Assert.IsFalse(closed);
        }

        [Test]
        public void FewerThanTwoChildrenIsNotAPath()
        {
            MakePath(1);

            Assert.IsFalse(PrefabPathSource.TryRead(_root, false, out var points, out _, out _));
            Assert.AreEqual(0, points.Count);
        }

        [Test]
        public void NoObjectIsNotAPath()
        {
            Assert.IsFalse(PrefabPathSource.TryRead(null, false, out _, out _, out _));
        }

        [Test]
        public void AnExtraReaderComesBeforeTheChildren()
        {
            MakePath(3);
            var reader = new FakeReader();
            PrefabPathSource.AddReader(reader);
            try
            {
                PrefabPathSource.TryRead(_root, false, out var points, out _, out var description);

                Assert.AreEqual(2, points.Count);
                Assert.AreEqual("fake", description);
                Assert.IsTrue(PrefabPathSource.HasExtraReaders);
            }
            finally
            {
                PrefabPathSource.RemoveReader(reader);
            }
        }

        [Test]
        public void AReaderThatDoesNotUnderstandFallsBackToTheChildren()
        {
            MakePath(3);
            var reader = new FakeReader { Understands = false };
            PrefabPathSource.AddReader(reader);
            try
            {
                PrefabPathSource.TryRead(_root, false, out var points, out _, out _);

                Assert.AreEqual(3, points.Count);
            }
            finally
            {
                PrefabPathSource.RemoveReader(reader);
            }
        }

        private sealed class FakeReader : IPrefabPathReader
        {
            public bool Understands = true;

            public bool TryRead(GameObject source, List<Vector3> points, out bool closed, out string description)
            {
                closed = false;
                description = "fake";
                if (!Understands)
                {
                    return false;
                }

                points.Add(Vector3.zero);
                points.Add(Vector3.one);
                return true;
            }
        }
    }
}
