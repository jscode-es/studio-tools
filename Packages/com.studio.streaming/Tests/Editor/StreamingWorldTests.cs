using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Streaming;
using UnityEngine;

namespace Studio.Editor.Modules.Streaming.Tests
{
    public sealed class StreamingWorldTests
    {
        private StreamingWorld _world;

        [SetUp]
        public void SetUp()
        {
            _world = ScriptableObject.CreateInstance<StreamingWorld>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_world);
        }

        private static CellEntry Entry(int x, int z, params CellLayerScene[] scenes)
        {
            var entry = new CellEntry { X = x, Z = z };
            entry.Scenes.AddRange(scenes);
            return entry;
        }

        [Test]
        public void LayerIndex_IgnoresCase_AndReturnsMinusOneWhenMissing()
        {
            _world.Configure(100f, Vector2.zero, new[] { new StreamingLayer { Name = "Base" }, new StreamingLayer { Name = "Props" } }, null);

            Assert.AreEqual(1, _world.LayerIndex("props"));
            Assert.AreEqual(-1, _world.LayerIndex("Missing"));
        }

        [Test]
        public void SceneFor_FindsTheSceneOfACellLayer()
        {
            _world.Configure(
                100f,
                Vector2.zero,
                new[] { new StreamingLayer() },
                new[] { Entry(2, -1, new CellLayerScene { Layer = 0, Scene = "Assets/A.unity" }) });

            Assert.AreEqual("Assets/A.unity", _world.SceneFor(new CellCoord(2, -1), 0));
            Assert.AreEqual(string.Empty, _world.SceneFor(new CellCoord(0, 0), 0));
            Assert.AreEqual(string.Empty, _world.SceneFor(new CellCoord(2, -1), 1));
        }

        [Test]
        public void ToLayout_SkipsEmptyScenesAndUnknownLayers()
        {
            _world.Configure(
                100f,
                Vector2.zero,
                new[] { new StreamingLayer() },
                new[]
                {
                    Entry(0, 0, new CellLayerScene { Layer = 0, Scene = "Assets/A.unity" }),
                    Entry(1, 0, new CellLayerScene { Layer = 0, Scene = string.Empty }),
                    Entry(2, 0, new CellLayerScene { Layer = 3, Scene = "Assets/C.unity" })
                });

            var layout = _world.ToLayout();

            Assert.AreEqual(1, layout.CellCount);
            Assert.IsTrue(layout.Has(new CellLayerKey(new CellCoord(0, 0), 0)));
        }

        [Test]
        public void Configure_ClampsTheCellSize()
        {
            _world.Configure(-5f, Vector2.zero, new List<StreamingLayer>(), null);

            Assert.AreEqual(1f, _world.CellSize, 0.001f);
        }
    }
}
