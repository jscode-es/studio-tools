using System;
using NUnit.Framework;
using Studio.Editor.Core;
using Studio.Runtime.LevelDesign.Dungeons;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign.Tests
{
    public sealed class DungeonBuilderTests
    {
        private GameObject _host;
        private DungeonBuilder _builder;
        private DungeonKit _kit;
        private GameObject[] _templates;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("Dungeon");
            _builder = _host.AddComponent<DungeonBuilder>();
            _kit = ScriptableObject.CreateInstance<DungeonKit>();
            _kit.CellSize = 4f;
            _kit.WallHeight = 3f;
            _templates = new[]
            {
                Template("Floor"), Template("Wall"), Template("Door"), Template("Ceiling"),
                Template("Start"), Template("Exit"), Template("Spawn"), Template("Crate"),
            };
            _kit.Floor = _templates[0];
            _kit.Wall = _templates[1];
            _kit.Door = _templates[2];
            _builder.Kit = _kit;
            _builder.Seed = 21;
            _builder.Settings.Width = 40;
            _builder.Settings.Height = 40;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var template in _templates)
            {
                UnityEngine.Object.DestroyImmediate(template);
            }

            UnityEngine.Object.DestroyImmediate(_kit);
            UnityEngine.Object.DestroyImmediate(_host);
        }

        private static GameObject Template(string name)
        {
            return new GameObject(name);
        }

        private int Count(string group)
        {
            var child = _builder.FindContainer().Find(group);
            return child == null ? 0 : child.childCount;
        }

        [Test]
        public void Build_MakesOneObjectPerFloorCellAndPerWall()
        {
            var layout = _builder.Build();

            var walls = 0;
            var doors = 0;
            foreach (var edge in layout.Edges)
            {
                if (edge.Kind == DungeonEdgeKind.Door)
                {
                    doors++;
                }
                else
                {
                    walls++;
                }
            }

            Assert.AreEqual(layout.FloorCount, Count("Floors"));
            Assert.AreEqual(walls, Count("Walls"));
            Assert.AreEqual(doors, Count("Doors"));
            Assert.IsNull(_builder.FindContainer().Find("Ceilings"), "No ceiling prefab, no ceiling group");
        }

        [Test]
        public void Build_PlacesFloorsOnTheCellCentresAndWallsOnTheEdges()
        {
            var layout = _builder.Build();

            var edge = layout.Edges[0];
            var step = DungeonGenerator.StepOf(edge.Side);
            var expectedWall = _builder.CellCenterLocal(edge.X, edge.Y) + new Vector3(step.x, 0f, step.y) * 2f;
            var walls = _builder.FindContainer().Find(edge.Kind == DungeonEdgeKind.Door ? "Doors" : "Walls");

            var found = false;
            foreach (Transform wall in walls)
            {
                if ((wall.localPosition - expectedWall).sqrMagnitude < 1e-4f)
                {
                    found = true;
                    var facing = wall.localRotation * Vector3.forward;
                    Assert.AreEqual(-step.x, facing.x, 1e-3f, "A wall faces into its cell");
                    Assert.AreEqual(-step.y, facing.z, 1e-3f);
                }
            }

            Assert.IsTrue(found);
            var floor = _builder.FindContainer().Find("Floors").GetChild(0);
            Assert.AreEqual(0f, floor.localPosition.y, 1e-4f);
            Assert.AreEqual(2f, floor.localPosition.x % 4f, 1e-3f);
        }

        [Test]
        public void Build_AddsCeilingsWhenTheKitHasOne()
        {
            _kit.Ceiling = _templates[3];

            var layout = _builder.Build();

            Assert.AreEqual(layout.FloorCount, Count("Ceilings"));
            Assert.AreEqual(3f, _builder.FindContainer().Find("Ceilings").GetChild(0).localPosition.y, 1e-4f);
        }

        [Test]
        public void Build_PlacesStartExitSpawnsAndProps()
        {
            _kit.StartMarker = _templates[4];
            _kit.ExitMarker = _templates[5];
            _kit.SpawnMarker = _templates[6];
            _kit.Props.Add(_templates[7]);

            var layout = _builder.Build();

            Assert.AreEqual(layout.Markers.Count, Count("Markers"));
            Assert.IsTrue(_builder.TryGetStartPosition(out var start));
            Assert.IsTrue(_builder.TryGetExitPosition(out var exit));
            Assert.AreNotEqual(start, exit);
        }

        [Test]
        public void Build_Twice_LeavesOneDungeon()
        {
            _builder.Build();
            _builder.Seed = 22;
            _builder.Build();

            var containers = 0;
            foreach (Transform child in _host.transform)
            {
                if (child.name == DungeonBuilder.ContainerName)
                {
                    containers++;
                }
            }

            Assert.AreEqual(1, containers);
        }

        [Test]
        public void Clear_RemovesTheDungeon()
        {
            _builder.Build();

            _builder.Clear();

            Assert.IsNull(_builder.FindContainer());
            Assert.IsNull(_builder.Layout);
        }

        [Test]
        public void Build_WithoutAUsableKit_Throws()
        {
            _kit.Wall = null;

            Assert.Throws<InvalidOperationException>(() => _builder.Build());
        }

        [Test]
        public void Build_FollowsTheTransformOfTheBuilder()
        {
            _host.transform.position = new Vector3(100f, 5f, -20f);

            _builder.Build();

            Assert.IsTrue(_builder.TryGetStartPosition(out var start));
            Assert.Greater(start.x, 100f);
            Assert.AreEqual(5f, start.y, 1e-3f);
        }

        [Test]
        public void Build_RaisesTheBuiltEvent()
        {
            DungeonLayout seen = null;
            _builder.Built += layout => seen = layout;

            var made = _builder.Build();

            Assert.AreSame(made, seen);
        }

        [Test]
        public void GetPreview_IsCachedUntilTheSeedChanges()
        {
            var first = _builder.GetPreview();
            var again = _builder.GetPreview();
            _builder.Seed = 99;
            var other = _builder.GetPreview();

            Assert.AreSame(first, again);
            Assert.AreNotSame(first, other);
        }

        [Test]
        public void PickProp_CyclesThroughTheKitsProps_AndSkipsEmptySlots()
        {
            _kit.Props.Add(null);
            _kit.Props.Add(_templates[7]);
            _kit.Props.Add(_templates[6]);

            Assert.AreSame(_templates[7], _kit.PickProp(0));
            Assert.AreSame(_templates[6], _kit.PickProp(1));
            Assert.AreSame(_templates[7], _kit.PickProp(2));
            _kit.Props.Clear();
            Assert.IsNull(_kit.PickProp(3));
        }
    }

    public sealed class DungeonChecksTests
    {
        private static int Count(DungeonFacts facts, StudioMessageSeverity severity)
        {
            var report = new StudioInspectorReport();
            DungeonChecks.Evaluate(report, facts);
            var count = 0;
            foreach (var message in report.Messages)
            {
                if (message.Severity == severity)
                {
                    count++;
                }
            }

            return count;
        }

        [Test]
        public void AGoodSetup_HasNoProblems()
        {
            var report = new StudioInspectorReport();

            DungeonChecks.Evaluate(report, new DungeonFacts(true, true, true, 8, 8, 1000));

            Assert.IsFalse(report.HasProblems);
            Assert.AreEqual(0, report.Count);
        }

        [Test]
        public void WithoutAKit_WarnsAndWithAnUnusableOne_Errors()
        {
            Assert.AreEqual(1, Count(new DungeonFacts(false, false, false, 8, 8, 100), StudioMessageSeverity.Warning));
            Assert.AreEqual(1, Count(new DungeonFacts(true, false, false, 8, 8, 100), StudioMessageSeverity.Error));
        }

        [Test]
        public void FewerThanTwoRooms_IsAnError_AndFewerThanAskedIsInfo()
        {
            Assert.AreEqual(1, Count(new DungeonFacts(true, true, true, 8, 1, 100), StudioMessageSeverity.Error));
            Assert.AreEqual(1, Count(new DungeonFacts(true, true, true, 8, 5, 100), StudioMessageSeverity.Info));
        }

        [Test]
        public void ManyObjects_Warn()
        {
            Assert.AreEqual(1, Count(new DungeonFacts(true, true, true, 8, 8, DungeonChecks.HeavyObjectCount + 1), StudioMessageSeverity.Warning));
        }

        [Test]
        public void ADoorlessKit_GetsAnInfo()
        {
            Assert.AreEqual(1, Count(new DungeonFacts(true, true, false, 8, 8, 100), StudioMessageSeverity.Info));
        }
    }
}
