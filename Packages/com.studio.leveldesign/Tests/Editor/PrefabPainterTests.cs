using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Studio.Editor.Modules.LevelDesign.Tests
{
    public sealed class PrefabScatterTests
    {
        [Test]
        public void CountFor_IsDensityTimesArea_AndAtLeastOne()
        {
            Assert.AreEqual(Mathf.RoundToInt(0.5f * Mathf.PI * 4f), PrefabScatter.CountFor(2f, 0.5f));
            Assert.AreEqual(1, PrefabScatter.CountFor(0.25f, 0.01f));
            Assert.AreEqual(1, PrefabScatter.CountFor(3f, -5f));
        }

        [Test]
        public void Disc_KeepsEveryPointInsideTheRadius()
        {
            var points = PrefabScatter.Disc(3f, 200, 0f, null, new System.Random(1));

            Assert.AreEqual(200, points.Count);
            Assert.IsTrue(points.All(p => p.magnitude <= 3f + 0.0001f));
        }

        [Test]
        public void Disc_RespectsTheMinimumDistance()
        {
            var points = PrefabScatter.Disc(5f, 60, 1f, null, new System.Random(2));

            for (var i = 0; i < points.Count; i++)
            {
                for (var j = i + 1; j < points.Count; j++)
                {
                    Assert.GreaterOrEqual((points[i] - points[j]).magnitude, 1f - 0.0001f);
                }
            }
        }

        [Test]
        public void Disc_KeepsAwayFromExistingPoints()
        {
            var existing = new List<Vector2> { Vector2.zero };

            var points = PrefabScatter.Disc(2f, 30, 1f, existing, new System.Random(3));

            Assert.IsTrue(points.All(p => p.magnitude >= 1f - 0.0001f));
        }

        [Test]
        public void Disc_GivesUpOnACrowdedArea()
        {
            // A 1 m disc cannot hold 50 points that are 2 m apart: it returns what fits instead of looping forever.
            var points = PrefabScatter.Disc(1f, 50, 2f, null, new System.Random(4));

            Assert.Less(points.Count, 50);
            Assert.GreaterOrEqual(points.Count, 1);
        }

        [Test]
        public void Disc_IsDeterministicForASeed()
        {
            var first = PrefabScatter.Disc(3f, 20, 0.3f, null, new System.Random(9));
            var second = PrefabScatter.Disc(3f, 20, 0.3f, null, new System.Random(9));

            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void Disc_WithNothingToPlace_IsEmpty()
        {
            Assert.IsEmpty(PrefabScatter.Disc(0f, 10, 0f, null, new System.Random(1)));
            Assert.IsEmpty(PrefabScatter.Disc(3f, 0, 0f, null, new System.Random(1)));
        }

        [Test]
        public void Tangents_ArePerpendicularToTheNormalAndToEachOther()
        {
            foreach (var normal in new[] { Vector3.up, Vector3.right, new Vector3(1f, 1f, 0f).normalized, Vector3.back })
            {
                PrefabScatter.Tangents(normal, out var first, out var second);

                Assert.AreEqual(0f, Vector3.Dot(first, normal), 0.0001f);
                Assert.AreEqual(0f, Vector3.Dot(second, normal), 0.0001f);
                Assert.AreEqual(0f, Vector3.Dot(first, second), 0.0001f);
                Assert.AreEqual(1f, first.magnitude, 0.0001f);
            }
        }
    }

    public sealed class PrefabPlacementMathTests
    {
        [Test]
        public void Rotation_OnFlatGroundWithoutRandomness_KeepsTheUpAxis()
        {
            var rotation = PrefabPlacementMath.Rotation(Vector3.up, 1f, false, 0f, new System.Random(1));

            Assert.AreEqual(1f, Vector3.Dot(rotation * Vector3.up, Vector3.up), 0.0001f);
        }

        [Test]
        public void Rotation_FullAlignment_FollowsTheNormal()
        {
            var normal = new Vector3(1f, 1f, 0f).normalized;

            var rotation = PrefabPlacementMath.Rotation(normal, 1f, true, 0f, new System.Random(5));

            Assert.AreEqual(1f, Vector3.Dot(rotation * Vector3.up, normal), 0.0001f);
        }

        [Test]
        public void Rotation_NoAlignment_StaysUprightOnASlope()
        {
            var normal = new Vector3(1f, 1f, 0f).normalized;

            var rotation = PrefabPlacementMath.Rotation(normal, 0f, true, 0f, new System.Random(5));

            Assert.AreEqual(1f, Vector3.Dot(rotation * Vector3.up, Vector3.up), 0.0001f);
        }

        [Test]
        public void Rotation_TiltNeverExceedsTheLimit()
        {
            var random = new System.Random(7);
            for (var i = 0; i < 200; i++)
            {
                var rotation = PrefabPlacementMath.Rotation(Vector3.up, 0f, true, 10f, random);

                Assert.LessOrEqual(Vector3.Angle(rotation * Vector3.up, Vector3.up), 10f + 0.01f);
            }
        }

        [Test]
        public void Rotation_RandomYawTurnsAroundTheUpAxisOnly()
        {
            var random = new System.Random(11);
            var angles = new HashSet<int>();
            for (var i = 0; i < 20; i++)
            {
                var rotation = PrefabPlacementMath.Rotation(Vector3.up, 0f, true, 0f, random);
                angles.Add(Mathf.RoundToInt(rotation.eulerAngles.y));

                Assert.AreEqual(1f, Vector3.Dot(rotation * Vector3.up, Vector3.up), 0.0001f);
            }

            Assert.Greater(angles.Count, 5);
        }

        [Test]
        public void Rotation_UsesTheSameRandomNumbersWhateverTheOptions()
        {
            // The seed must give the same placement (yaw) whether tilt is on or off, so ghosts and results match.
            var withTilt = new System.Random(3);
            var withoutTilt = new System.Random(3);

            PrefabPlacementMath.Rotation(Vector3.up, 0f, true, 20f, withTilt);
            PrefabPlacementMath.Rotation(Vector3.up, 0f, true, 0f, withoutTilt);

            Assert.AreEqual(withTilt.NextDouble(), withoutTilt.NextDouble());
        }

        [Test]
        public void Scale_StaysBetweenTheLimits_EvenIfTheyAreSwapped()
        {
            var random = new System.Random(2);
            for (var i = 0; i < 100; i++)
            {
                Assert.That(PrefabPlacementMath.Scale(1.5f, 0.5f, random), Is.InRange(0.5f, 1.5f));
            }
        }

        [Test]
        public void PickWeighted_NeverPicksAZeroWeight()
        {
            var weights = new List<float> { 0f, 1f, 0f, 3f };
            var random = new System.Random(4);
            for (var i = 0; i < 500; i++)
            {
                var index = PrefabPlacementMath.PickWeighted(weights, random);

                Assert.That(index, Is.EqualTo(1).Or.EqualTo(3));
            }
        }

        [Test]
        public void PickWeighted_FollowsTheWeights()
        {
            var weights = new List<float> { 1f, 3f };
            var random = new System.Random(8);
            var counts = new int[2];
            for (var i = 0; i < 4000; i++)
            {
                counts[PrefabPlacementMath.PickWeighted(weights, random)]++;
            }

            // About three quarters should be the heavier one.
            Assert.That(counts[1] / 4000f, Is.InRange(0.70f, 0.80f));
        }

        [Test]
        public void PickWeighted_WithoutUsableWeights_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, PrefabPlacementMath.PickWeighted(new List<float>(), new System.Random(1)));
            Assert.AreEqual(-1, PrefabPlacementMath.PickWeighted(new List<float> { 0f, -2f }, new System.Random(1)));
        }
    }

    public sealed class PrefabPaletteTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        private GameObject NewObject(string name)
        {
            var gameObject = new GameObject(name);
            _created.Add(gameObject);
            return gameObject;
        }

        private PrefabPalette NewPalette()
        {
            var palette = ScriptableObject.CreateInstance<PrefabPalette>();
            _created.Add(palette);
            return palette;
        }

        [Test]
        public void Add_RejectsNullAndDuplicates()
        {
            var palette = NewPalette();
            var rock = NewObject("Rock");

            Assert.IsFalse(palette.Add(null));
            Assert.IsTrue(palette.Add(rock));
            Assert.IsFalse(palette.Add(rock));
            Assert.AreEqual(1, palette.Items.Count);
        }

        [Test]
        public void Remove_TakesTheItemOutAndRejectsBadIndexes()
        {
            var palette = NewPalette();
            palette.Add(NewObject("A"));
            palette.Add(NewObject("B"));

            Assert.IsFalse(palette.RemoveAt(5));
            Assert.IsFalse(palette.RemoveAt(-1));
            Assert.IsTrue(palette.RemoveAt(0));
            Assert.AreEqual("B", palette.Items[0].Prefab.name);
        }

        [Test]
        public void ValidItems_SkipsDeletedPrefabs()
        {
            var palette = NewPalette();
            var kept = NewObject("Kept");
            var deleted = NewObject("Deleted");
            palette.Add(kept);
            palette.Add(deleted);

            Object.DestroyImmediate(deleted);

            Assert.AreEqual(1, palette.ValidItems().Count);
            Assert.AreSame(kept, palette.ValidItems()[0].Prefab);
        }

        [Test]
        public void Rules_AreClampedToSaneValues()
        {
            var palette = NewPalette();

            palette.SetRadius(10000f);
            Assert.AreEqual(PrefabPalette.MaxRadius, palette.Radius);

            palette.SetRadius(0f);
            Assert.AreEqual(PrefabPalette.MinRadius, palette.Radius);
        }

        [Test]
        public void Query_MatchesThePrefabName_AndEveryWord()
        {
            var palette = NewPalette();
            palette.Add(NewObject("Rock_Large"));
            palette.Add(NewObject("Rock_Small"));
            palette.Add(NewObject("Tree_Oak"));

            Assert.AreEqual(3, PrefabPaletteQuery.Filter(palette.Items, string.Empty).Count);
            Assert.AreEqual(2, PrefabPaletteQuery.Filter(palette.Items, "rock").Count);
            Assert.AreEqual(1, PrefabPaletteQuery.Filter(palette.Items, "rock small").Count);
            Assert.AreEqual(0, PrefabPaletteQuery.Filter(palette.Items, "cactus").Count);
        }
    }

    public sealed class PrefabContainersTests
    {
        private const string TestRoot = "StudioTestContainers";

        [TearDown]
        public void TearDown()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == TestRoot)
                {
                    Object.DestroyImmediate(root);
                }
            }
        }

        [Test]
        public void Normalize_CleansThePath()
        {
            Assert.AreEqual("Env/Rocks", PrefabContainers.Normalize("  /Env//Rocks/ "));
            Assert.AreEqual("Env/Big Rocks", PrefabContainers.Normalize("Env / Big Rocks"));
        }

        [Test]
        public void Normalize_AnEmptyPathUsesTheDefault()
        {
            Assert.AreEqual(PrefabContainers.DefaultPath, PrefabContainers.Normalize(null));
            Assert.AreEqual(PrefabContainers.DefaultPath, PrefabContainers.Normalize(" / "));
        }

        [Test]
        public void Find_DoesNotCreateAnything()
        {
            Assert.IsNull(PrefabContainers.Find(TestRoot + "/Missing"));
            Assert.IsNull(GameObject.Find(TestRoot));
        }

        [Test]
        public void GetOrCreate_BuildsTheHierarchyOnce()
        {
            var first = PrefabContainers.GetOrCreate(TestRoot + "/Env/Rocks");
            var second = PrefabContainers.GetOrCreate(TestRoot + "/Env/Rocks");

            Assert.AreSame(first, second);
            Assert.AreEqual("Rocks", first.name);
            Assert.AreEqual("Env", first.parent.name);
            Assert.AreEqual(TestRoot, first.parent.parent.name);
            Assert.AreSame(first, PrefabContainers.Find(TestRoot + "/Env/Rocks"));
        }
    }
}
