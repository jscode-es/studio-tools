using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit.Tests
{
    public sealed class TerrainLayerEvaluatorTests
    {
        private const int Resolution = 65;
        private static readonly Vector3 Size = new Vector3(64f, 100f, 64f);

        private static float[,] Flat(float value)
        {
            var heights = new float[Resolution, Resolution];
            for (var y = 0; y < Resolution; y++)
            {
                for (var x = 0; x < Resolution; x++)
                {
                    heights[y, x] = value;
                }
            }

            return heights;
        }

        private static TerrainShapeLayer Layer(TerrainLayerKind kind)
        {
            return TerrainShapeLayer.Create(kind, new Vector2(Size.x, Size.z));
        }

        [Test]
        public void Evaluate_WithoutLayers_ReturnsACopyOfTheBase()
        {
            var baseHeights = Flat(0.3f);

            var result = TerrainLayerEvaluator.Evaluate(baseHeights, Size, new List<TerrainShapeLayer>());

            Assert.AreNotSame(baseHeights, result);
            Assert.AreEqual(0.3f, result[10, 10], 1e-6f);
        }

        [Test]
        public void Evaluate_NeverChangesTheBase()
        {
            var baseHeights = Flat(0.3f);
            var hill = Layer(TerrainLayerKind.Hill);

            TerrainLayerEvaluator.Evaluate(baseHeights, Size, new List<TerrainShapeLayer> { hill });

            Assert.AreEqual(0.3f, baseHeights[32, 32], 1e-6f);
        }

        [Test]
        public void Evaluate_RejectsAHeightmapThatIsNotSquare()
        {
            Assert.Throws<System.ArgumentException>(() => TerrainLayerEvaluator.Evaluate(new float[4, 8], Size, null));
        }

        [Test]
        public void Hill_RaisesTheCentreByItsHeightAndLeavesTheFarGroundAlone()
        {
            var hill = Layer(TerrainLayerKind.Hill);
            hill.Center = new Vector2(32f, 32f);
            hill.Radius = 4f;
            hill.Falloff = 6f;
            hill.Height = 20f;

            var result = TerrainLayerEvaluator.Evaluate(Flat(0.3f), Size, new List<TerrainShapeLayer> { hill });

            Assert.AreEqual(0.5f, result[32, 32], 1e-4f);
            Assert.AreEqual(0.3f, result[0, 0], 1e-6f);
        }

        [Test]
        public void Hill_WithANegativeHeightDigsAndNeverGoesBelowZero()
        {
            var hill = Layer(TerrainLayerKind.Hill);
            hill.Center = new Vector2(32f, 32f);
            hill.Radius = 4f;
            hill.Height = -90f;

            var result = TerrainLayerEvaluator.Evaluate(Flat(0.3f), Size, new List<TerrainShapeLayer> { hill });

            Assert.AreEqual(0f, result[32, 32], 1e-6f);
        }

        [Test]
        public void DisabledLayers_AreIgnored()
        {
            var hill = Layer(TerrainLayerKind.Hill);
            hill.Enabled = false;

            var result = TerrainLayerEvaluator.Evaluate(Flat(0.3f), Size, new List<TerrainShapeLayer> { hill });

            Assert.AreEqual(0.3f, result[32, 32], 1e-6f);
        }

        [Test]
        public void Opacity_ScalesTheEffect()
        {
            var hill = Layer(TerrainLayerKind.Hill);
            hill.Center = new Vector2(32f, 32f);
            hill.Radius = 4f;
            hill.Height = 20f;
            hill.Opacity = 0.5f;

            var result = TerrainLayerEvaluator.Evaluate(Flat(0.3f), Size, new List<TerrainShapeLayer> { hill });

            Assert.AreEqual(0.4f, result[32, 32], 1e-4f);
        }

        [Test]
        public void Plateau_FlattensItsAreaToTheGivenHeight()
        {
            var baseHeights = Flat(0.3f);
            baseHeights[32, 33] = 0.6f;
            var plateau = Layer(TerrainLayerKind.Plateau);
            plateau.Center = new Vector2(32f, 32f);
            plateau.Radius = 5f;
            plateau.Falloff = 0f;
            plateau.UseGroundHeight = false;
            plateau.Height = 40f;

            var result = TerrainLayerEvaluator.Evaluate(baseHeights, Size, new List<TerrainShapeLayer> { plateau });

            Assert.AreEqual(0.4f, result[32, 32], 1e-4f);
            Assert.AreEqual(0.4f, result[32, 33], 1e-4f);
            Assert.AreEqual(0.3f, result[0, 0], 1e-6f);
        }

        [Test]
        public void Plateau_CanKeepTheGroundHeightOfItsCentre()
        {
            var baseHeights = Flat(0.3f);
            baseHeights[32, 32] = 0.55f;
            var plateau = Layer(TerrainLayerKind.Plateau);
            plateau.Center = new Vector2(32f, 32f);
            plateau.Radius = 5f;
            plateau.Falloff = 0f;
            plateau.UseGroundHeight = true;

            var result = TerrainLayerEvaluator.Evaluate(baseHeights, Size, new List<TerrainShapeLayer> { plateau });

            Assert.AreEqual(0.55f, result[30, 30], 1e-4f);
        }

        [Test]
        public void Smooth_SoftensASpike()
        {
            var baseHeights = Flat(0.2f);
            baseHeights[32, 32] = 0.9f;
            var smooth = Layer(TerrainLayerKind.Smooth);
            smooth.UseArea = false;
            smooth.Iterations = 2;

            var result = TerrainLayerEvaluator.Evaluate(baseHeights, Size, new List<TerrainShapeLayer> { smooth });

            Assert.Less(result[32, 32], 0.5f);
        }

        [Test]
        public void Noise_IsDeterministicAndRespectsItsArea()
        {
            var noise = Layer(TerrainLayerKind.Noise);
            noise.UseArea = true;
            noise.Center = new Vector2(32f, 32f);
            noise.Radius = 8f;
            noise.Falloff = 0f;
            var layers = new List<TerrainShapeLayer> { noise };

            var first = TerrainLayerEvaluator.Evaluate(Flat(0.2f), Size, layers);
            var second = TerrainLayerEvaluator.Evaluate(Flat(0.2f), Size, layers);

            Assert.AreEqual(first[30, 30], second[30, 30]);
            Assert.AreEqual(0.2f, first[0, 0], 1e-6f);
            var changed = false;
            for (var y = 28; y <= 36 && !changed; y++)
            {
                for (var x = 28; x <= 36; x++)
                {
                    if (Mathf.Abs(first[y, x] - 0.2f) > 1e-5f)
                    {
                        changed = true;
                        break;
                    }
                }
            }

            Assert.IsTrue(changed);
        }

        [Test]
        public void Layers_AreAppliedInOrder()
        {
            var hill = Layer(TerrainLayerKind.Hill);
            hill.Center = new Vector2(32f, 32f);
            hill.Radius = 4f;
            hill.Height = 30f;
            var plateau = Layer(TerrainLayerKind.Plateau);
            plateau.Center = new Vector2(32f, 32f);
            plateau.Radius = 10f;
            plateau.UseGroundHeight = false;
            plateau.Height = 10f;

            var hillThenPlateau = TerrainLayerEvaluator.Evaluate(Flat(0.3f), Size, new List<TerrainShapeLayer> { hill, plateau });
            var plateauThenHill = TerrainLayerEvaluator.Evaluate(Flat(0.3f), Size, new List<TerrainShapeLayer> { plateau, hill });

            Assert.AreEqual(0.1f, hillThenPlateau[32, 32], 1e-4f);
            Assert.AreEqual(0.4f, plateauThenHill[32, 32], 1e-4f);
        }

        [Test]
        public void Evaluate_CanBeCancelled()
        {
            var layers = new List<TerrainShapeLayer> { Layer(TerrainLayerKind.Hill) };

            Assert.IsNull(TerrainLayerEvaluator.Evaluate(Flat(0.3f), Size, layers, progress => true));
        }

        [Test]
        public void Road_LevelsAStripAndLeavesTheFarGroundAlone()
        {
            var baseHeights = Flat(0.3f);
            for (var y = 0; y < Resolution; y++)
            {
                for (var x = 0; x < Resolution; x++)
                {
                    baseHeights[y, x] = 0.3f + 0.2f * Mathf.Sin(x * 0.5f);
                }
            }

            var road = Layer(TerrainLayerKind.Road);
            road.Points = new List<Vector2> { new Vector2(4f, 32f), new Vector2(60f, 32f) };
            road.Width = 6f;
            road.Falloff = 4f;
            road.Levelling = 20;

            var result = TerrainLayerEvaluator.Evaluate(baseHeights, Size, new List<TerrainShapeLayer> { road });

            var roughness = 0f;
            for (var x = 12; x < 52; x++)
            {
                roughness += Mathf.Abs(result[32, x + 1] - result[32, x]);
            }

            var before = 0f;
            for (var x = 12; x < 52; x++)
            {
                before += Mathf.Abs(baseHeights[32, x + 1] - baseHeights[32, x]);
            }

            Assert.Less(roughness, before * 0.5f);
            Assert.AreEqual(baseHeights[2, 30], result[2, 30], 1e-6f);
        }

        [Test]
        public void River_NeverClimbsAndIsCutBelowTheGround()
        {
            var baseHeights = Flat(0.3f);
            for (var y = 0; y < Resolution; y++)
            {
                for (var x = 0; x < Resolution; x++)
                {
                    baseHeights[y, x] = 0.2f + 0.4f * x / (Resolution - 1);
                }
            }

            var river = Layer(TerrainLayerKind.River);
            river.Points = new List<Vector2> { new Vector2(2f, 32f), new Vector2(60f, 32f) };
            river.Width = 4f;
            river.Falloff = 4f;
            river.Depth = 5f;
            river.Levelling = 4;

            var result = TerrainLayerEvaluator.Evaluate(baseHeights, Size, new List<TerrainShapeLayer> { river });

            for (var x = 4; x < 58; x++)
            {
                // The bank profile adds up to BankRise * depth * (distance / half width)^2 when the nearest path sample is
                // not exactly on the cell, so the centre line may wobble by a few thousandths but must not climb.
                Assert.LessOrEqual(result[32, x + 1], result[32, x] + 0.005f, "The river climbs at x=" + x);
            }

            Assert.Less(result[32, 40], baseHeights[32, 40] - 0.05f);
            Assert.AreEqual(baseHeights[2, 40], result[2, 40], 1e-6f);
        }

        [Test]
        public void RiverBedProfile_NeverIncreases()
        {
            var ground = new[] { 0.5f, 0.6f, 0.4f, 0.7f, 0.2f };

            var bed = RiverCarver.BedProfile(ground, 0.05f, 0);

            for (var i = 1; i < bed.Length; i++)
            {
                Assert.LessOrEqual(bed[i], bed[i - 1]);
            }

            Assert.AreEqual(0.45f, bed[0], 1e-6f);
        }

        [Test]
        public void PathWithOnePoint_ChangesNothing()
        {
            var road = Layer(TerrainLayerKind.Road);
            road.Points = new List<Vector2> { new Vector2(10f, 10f) };

            var result = TerrainLayerEvaluator.Evaluate(Flat(0.3f), Size, new List<TerrainShapeLayer> { road });

            Assert.AreEqual(0.3f, result[10, 10], 1e-6f);
        }
    }

    public sealed class TerrainHeightStorageTests
    {
        [Test]
        public void EncodeDecode_RoundTripsWithinTheStoragePrecision()
        {
            var heights = new float[5, 5];
            for (var y = 0; y < 5; y++)
            {
                for (var x = 0; x < 5; x++)
                {
                    heights[y, x] = (y * 5 + x) / 24f;
                }
            }

            var decoded = TerrainHeightStorage.Decode(TerrainHeightStorage.Encode(heights));

            Assert.AreEqual(5, decoded.GetLength(0));
            Assert.AreEqual(5, decoded.GetLength(1));
            for (var y = 0; y < 5; y++)
            {
                for (var x = 0; x < 5; x++)
                {
                    Assert.AreEqual(heights[y, x], decoded[y, x], 1f / 65535f);
                }
            }
        }

        [Test]
        public void Decode_RejectsBrokenData()
        {
            Assert.Throws<InvalidDataException>(() => TerrainHeightStorage.Decode(new byte[3]));
            var bytes = TerrainHeightStorage.Encode(new float[4, 4]);
            var truncated = new byte[bytes.Length - 2];
            System.Array.Copy(bytes, truncated, truncated.Length);
            Assert.Throws<InvalidDataException>(() => TerrainHeightStorage.Decode(truncated));
        }

        [Test]
        public void Checksum_ChangesWhenACellChanges_AndSurvivesTheRoundTrip()
        {
            var heights = new float[4, 4];
            heights[1, 1] = 0.5f;
            var same = TerrainHeightStorage.Decode(TerrainHeightStorage.Encode(heights));
            var other = (float[,])heights.Clone();
            other[2, 2] = 0.25f;

            Assert.AreEqual(TerrainHeightStorage.Checksum(heights), TerrainHeightStorage.Checksum(same));
            Assert.AreNotEqual(TerrainHeightStorage.Checksum(heights), TerrainHeightStorage.Checksum(other));
        }
    }

    public sealed class TerrainPathSourceTests
    {
        private sealed class FakeReader : ITerrainPathReader
        {
            public bool TryRead(GameObject source, float spacing, List<Vector3> points, out string description)
            {
                points.Add(new Vector3(1f, 0f, 2f));
                points.Add(new Vector3(3f, 0f, 4f));
                points.Add(new Vector3(5f, 0f, 6f));
                description = "a fake path";
                return true;
            }
        }

        private GameObject _terrainObject;
        private GameObject _source;
        private TerrainData _data;
        private Terrain _terrain;

        [SetUp]
        public void SetUp()
        {
            _data = new TerrainData { heightmapResolution = 33 };
            _data.size = new Vector3(100f, 50f, 100f);
            _terrainObject = Terrain.CreateTerrainGameObject(_data);
            _terrainObject.transform.position = new Vector3(10f, 0f, 20f);
            _terrain = _terrainObject.GetComponent<Terrain>();
            _source = new GameObject("Path");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_source);
            Object.DestroyImmediate(_terrainObject);
            Object.DestroyImmediate(_data);
        }

        private void AddChild(Vector3 position)
        {
            var child = new GameObject("Point");
            child.transform.SetParent(_source.transform);
            child.transform.position = position;
        }

        [Test]
        public void TryRead_UsesTheChildrenAsTerrainMetres()
        {
            AddChild(new Vector3(20f, 0f, 30f));
            AddChild(new Vector3(50f, 0f, 60f));
            var result = new List<Vector2>();

            var found = TerrainPathSource.TryRead(_terrain, _source, 2f, result, out var description);

            Assert.IsTrue(found);
            Assert.AreEqual(2, result.Count);
            Assert.AreEqual(10f, result[0].x, 1e-3f);
            Assert.AreEqual(10f, result[0].y, 1e-3f);
            StringAssert.Contains("children", description);
        }

        [Test]
        public void TryRead_NeedsAtLeastTwoPoints()
        {
            AddChild(Vector3.zero);

            Assert.IsFalse(TerrainPathSource.TryRead(_terrain, _source, 2f, new List<Vector2>(), out _));
        }

        [Test]
        public void TryRead_PrefersARegisteredReader()
        {
            var reader = new FakeReader();
            TerrainPathSource.AddReader(reader);
            try
            {
                var result = new List<Vector2>();

                var found = TerrainPathSource.TryRead(_terrain, _source, 2f, result, out var description);

                Assert.IsTrue(found);
                Assert.AreEqual(3, result.Count);
                Assert.AreEqual("a fake path", description);
            }
            finally
            {
                TerrainPathSource.RemoveReader(reader);
            }
        }
    }

    public sealed class TerrainLayerStackServiceTests
    {
        private const int Resolution = 33;
        private TerrainData _data;
        private TerrainLayerStack _stack;

        [SetUp]
        public void SetUp()
        {
            _data = new TerrainData { heightmapResolution = Resolution };
            _data.size = new Vector3(100f, 50f, 100f);
            _stack = ScriptableObject.CreateInstance<TerrainLayerStack>();
            var hill = TerrainShapeLayer.Create(TerrainLayerKind.Hill, new Vector2(100f, 100f));
            hill.Height = 10f;
            _stack.Layers.Add(hill);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_stack);
            Object.DestroyImmediate(_data);
        }

        /// <summary>Gives the terrain a flat shape and returns it as the terrain stores it (heights are quantised on write).</summary>
        private float[,] Prepare()
        {
            var heights = new float[Resolution, Resolution];
            for (var y = 0; y < Resolution; y++)
            {
                for (var x = 0; x < Resolution; x++)
                {
                    heights[y, x] = 0.25f;
                }
            }

            _data.SetHeights(0, 0, heights);
            return TerrainEditing.ReadHeights(_data);
        }

        [Test]
        public void Apply_WritesTheResultAndRemembersIt()
        {
            var baseHeights = Prepare();

            var result = TerrainLayerStackService.ApplyHeights(_stack, _data, baseHeights, false, null);

            Assert.AreEqual(StackApplyStatus.Applied, result.Status);
            Assert.IsTrue(_stack.HasResult);
            Assert.Greater(_data.GetHeights(Resolution / 2, Resolution / 2, 1, 1)[0, 0], 0.3f);
        }

        [Test]
        public void Apply_Twice_GivesTheSameTerrain()
        {
            var baseHeights = Prepare();

            TerrainLayerStackService.ApplyHeights(_stack, _data, baseHeights, false, null);
            var first = TerrainHeightStorage.Checksum(TerrainEditing.ReadHeights(_data));
            var second = TerrainLayerStackService.ApplyHeights(_stack, _data, baseHeights, false, null);

            Assert.AreEqual(StackApplyStatus.Applied, second.Status);
            Assert.AreEqual(first, TerrainHeightStorage.Checksum(TerrainEditing.ReadHeights(_data)));
        }

        [Test]
        public void Apply_RefusesWhenTheTerrainWasEditedByHand_UnlessForced()
        {
            var baseHeights = Prepare();
            TerrainLayerStackService.ApplyHeights(_stack, _data, baseHeights, false, null);
            var edited = TerrainEditing.ReadHeights(_data);
            edited[3, 3] = 0.9f;
            _data.SetHeights(0, 0, edited);

            var refused = TerrainLayerStackService.ApplyHeights(_stack, _data, baseHeights, false, null);
            var forced = TerrainLayerStackService.ApplyHeights(_stack, _data, baseHeights, true, null);

            Assert.AreEqual(StackApplyStatus.TerrainChanged, refused.Status);
            Assert.AreEqual(StackApplyStatus.Applied, forced.Status);
        }

        [Test]
        public void Apply_TheFirstTimeNeedsTheTerrainToMatchTheBase()
        {
            var baseHeights = Prepare();
            var different = TerrainEditing.ReadHeights(_data);
            different[5, 5] = 0.8f;
            _data.SetHeights(0, 0, different);

            var result = TerrainLayerStackService.ApplyHeights(_stack, _data, baseHeights, false, null);

            Assert.AreEqual(StackApplyStatus.TerrainChanged, result.Status);
        }

        [Test]
        public void Apply_RejectsABaseOfAnotherResolution()
        {
            var result = TerrainLayerStackService.ApplyHeights(_stack, _data, new float[17, 17], false, null);

            Assert.AreEqual(StackApplyStatus.ResolutionMismatch, result.Status);
        }

        [Test]
        public void Apply_Cancelled_LeavesTheTerrainAlone()
        {
            var baseHeights = Prepare();
            var before = TerrainHeightStorage.Checksum(TerrainEditing.ReadHeights(_data));

            var result = TerrainLayerStackService.ApplyHeights(_stack, _data, baseHeights, false, progress => true);

            Assert.AreEqual(StackApplyStatus.Cancelled, result.Status);
            Assert.AreEqual(before, TerrainHeightStorage.Checksum(TerrainEditing.ReadHeights(_data)));
            Assert.IsFalse(_stack.HasResult);
        }

        [Test]
        public void Apply_WithoutABaseFileReportsIt()
        {
            var result = TerrainLayerStackService.Apply(_stack, _data, false, null);

            Assert.AreEqual(StackApplyStatus.MissingBase, result.Status);
        }
    }

    public sealed class TerrainShapeLayerTests
    {
        [Test]
        public void Create_CentresTheLayerOnTheTerrain()
        {
            var layer = TerrainShapeLayer.Create(TerrainLayerKind.Hill, new Vector2(400f, 200f));

            Assert.AreEqual(new Vector2(200f, 100f), layer.Center);
            Assert.IsTrue(layer.AreaApplies);
        }

        [Test]
        public void AreaApplies_OnlyForNoiseAndSmoothWhenLimited()
        {
            var noise = TerrainShapeLayer.Create(TerrainLayerKind.Noise, new Vector2(100f, 100f));
            var road = TerrainShapeLayer.Create(TerrainLayerKind.Road, new Vector2(100f, 100f));

            Assert.IsFalse(noise.AreaApplies);
            noise.UseArea = true;
            Assert.IsTrue(noise.AreaApplies);
            Assert.IsFalse(road.AreaApplies);
            Assert.IsTrue(road.UsesPath);
        }
    }
}
