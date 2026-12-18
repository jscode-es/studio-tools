using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.LevelDesign.Dungeons;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign.Tests
{
    public sealed class DungeonGeneratorTests
    {
        private static DungeonSettings Settings()
        {
            return new DungeonSettings { Width = 50, Height = 50, RoomCount = 9, MinRoomSize = 4, MaxRoomSize = 8, RoomSpacing = 3, CorridorWidth = 1, LoopChance = 0.3f, SpawnDensity = 0.05f, PropDensity = 0.08f };
        }

        private static string Fingerprint(DungeonLayout layout)
        {
            var text = new System.Text.StringBuilder();
            for (var y = 0; y < layout.Height; y++)
            {
                for (var x = 0; x < layout.Width; x++)
                {
                    text.Append((int)layout.Cells[x, y]);
                }
            }

            foreach (var edge in layout.Edges)
            {
                text.Append('|').Append(edge.X).Append(',').Append(edge.Y).Append(',').Append((int)edge.Side).Append((int)edge.Kind);
            }

            foreach (var marker in layout.Markers)
            {
                text.Append('#').Append((int)marker.Kind).Append(marker.X).Append(',').Append(marker.Y).Append(',').Append(marker.Variant).Append(',').Append(marker.Turn);
            }

            return text.ToString();
        }

        /// <summary>The cells reachable from a start cell by walking through open edges (no wall between).</summary>
        private static HashSet<int> Reachable(DungeonLayout layout, int startX, int startY)
        {
            var walls = new HashSet<long>();
            foreach (var edge in layout.Edges)
            {
                if (edge.Kind == DungeonEdgeKind.Wall)
                {
                    var step = DungeonGenerator.StepOf(edge.Side);
                    walls.Add(Key(layout, edge.X, edge.Y, edge.X + step.x, edge.Y + step.y));
                }
            }

            var seen = new HashSet<int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(new Vector2Int(startX, startY));
            seen.Add(startY * layout.Width + startX);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                for (var i = 0; i < 4; i++)
                {
                    var step = DungeonGenerator.StepOf((DungeonSide)i);
                    var nx = cell.x + step.x;
                    var ny = cell.y + step.y;
                    if (!layout.IsFloor(nx, ny) || walls.Contains(Key(layout, cell.x, cell.y, nx, ny)))
                    {
                        continue;
                    }

                    if (seen.Add(ny * layout.Width + nx))
                    {
                        queue.Enqueue(new Vector2Int(nx, ny));
                    }
                }
            }

            return seen;
        }

        private static long Key(DungeonLayout layout, int ax, int ay, int bx, int by)
        {
            var a = (long)ay * layout.Width + ax;
            var b = (long)by * layout.Width + bx;
            return a < b ? a * 100000L + b : b * 100000L + a;
        }

        [Test]
        public void SameSeed_GivesTheSameDungeon()
        {
            Assert.AreEqual(Fingerprint(DungeonGenerator.Generate(Settings(), 42)), Fingerprint(DungeonGenerator.Generate(Settings(), 42)));
        }

        [Test]
        public void DifferentSeeds_GiveDifferentDungeons()
        {
            Assert.AreNotEqual(Fingerprint(DungeonGenerator.Generate(Settings(), 1)), Fingerprint(DungeonGenerator.Generate(Settings(), 2)));
        }

        [Test]
        public void Rooms_AreInsideTheMapAndKeepTheirDistance()
        {
            var settings = Settings();
            for (var seed = 1; seed <= 20; seed++)
            {
                var layout = DungeonGenerator.Generate(settings, seed);
                for (var i = 0; i < layout.Rooms.Count; i++)
                {
                    var rect = layout.Rooms[i].Rect;
                    Assert.GreaterOrEqual(rect.X, 1);
                    Assert.GreaterOrEqual(rect.Y, 1);
                    Assert.LessOrEqual(rect.Right, settings.Width - 1);
                    Assert.LessOrEqual(rect.Top, settings.Height - 1);
                    for (var j = i + 1; j < layout.Rooms.Count; j++)
                    {
                        Assert.IsFalse(rect.IsCloserThan(layout.Rooms[j].Rect, settings.RoomSpacing), "Rooms " + i + " and " + j + " are too close (seed " + seed + ")");
                    }
                }
            }
        }

        [Test]
        public void EveryRoomCanBeReachedFromTheStart_ThroughDoors()
        {
            for (var seed = 1; seed <= 30; seed++)
            {
                var layout = DungeonGenerator.Generate(Settings(), seed);
                Assert.IsTrue(layout.Success, "Seed " + seed);
                var start = layout.Rooms[0].Rect;
                var reachable = Reachable(layout, start.CenterX, start.CenterY);
                Assert.AreEqual(layout.FloorCount, reachable.Count, "Some floor cannot be reached (seed " + seed + ")");
            }
        }

        [Test]
        public void WideCorridors_StillConnectEverything()
        {
            var settings = Settings();
            settings.CorridorWidth = 3;
            for (var seed = 1; seed <= 15; seed++)
            {
                var layout = DungeonGenerator.Generate(settings, seed);
                var start = layout.Rooms[0].Rect;
                Assert.AreEqual(layout.FloorCount, Reachable(layout, start.CenterX, start.CenterY).Count, "Seed " + seed);
            }
        }

        [Test]
        public void NoLoops_GivesATree()
        {
            var settings = Settings();
            settings.LoopChance = 0f;

            var layout = DungeonGenerator.Generate(settings, 7);

            Assert.AreEqual(layout.Rooms.Count - 1, layout.Connections.Count);
        }

        [Test]
        public void FloorIsNeverOpenToTheOutside()
        {
            for (var seed = 1; seed <= 15; seed++)
            {
                var layout = DungeonGenerator.Generate(Settings(), seed);
                var walls = new HashSet<long>();
                foreach (var edge in layout.Edges)
                {
                    var step = DungeonGenerator.StepOf(edge.Side);
                    walls.Add(((long)edge.Y * layout.Width + edge.X) * 4 + (int)edge.Side);
                    walls.Add(((long)(edge.Y + step.y) * layout.Width + edge.X + step.x) * 4 + (int)DungeonGenerator.Opposite(edge.Side));
                }

                for (var y = 0; y < layout.Height; y++)
                {
                    for (var x = 0; x < layout.Width; x++)
                    {
                        if (!layout.IsFloor(x, y))
                        {
                            continue;
                        }

                        for (var i = 0; i < 4; i++)
                        {
                            var step = DungeonGenerator.StepOf((DungeonSide)i);
                            if (!layout.IsFloor(x + step.x, y + step.y))
                            {
                                Assert.IsTrue(walls.Contains(((long)y * layout.Width + x) * 4 + i), "Open edge at " + x + "," + y + " side " + i + " (seed " + seed + ")");
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void Doors_JoinARoomToACorridor()
        {
            var layout = DungeonGenerator.Generate(Settings(), 5);
            var doors = 0;
            foreach (var edge in layout.Edges)
            {
                if (edge.Kind != DungeonEdgeKind.Door)
                {
                    continue;
                }

                doors++;
                var step = DungeonGenerator.StepOf(edge.Side);
                Assert.GreaterOrEqual(layout.RoomIds[edge.X, edge.Y], 0, "A door belongs to the room cell");
                Assert.AreEqual(DungeonCellKind.Corridor, layout.Cells[edge.X + step.x, edge.Y + step.y]);
            }

            Assert.GreaterOrEqual(doors, layout.Rooms.Count, "Every room has at least one door");
        }

        [Test]
        public void StartAndExit_AreDifferentAndTheExitIsTheFarthest()
        {
            var layout = DungeonGenerator.Generate(Settings(), 11);

            var start = -1;
            var exit = -1;
            var maxHops = 0;
            foreach (var room in layout.Rooms)
            {
                maxHops = Mathf.Max(maxHops, room.Hops);
                if (room.Kind == DungeonRoomKind.Start)
                {
                    start = room.Index;
                }
                else if (room.Kind == DungeonRoomKind.Exit)
                {
                    exit = room.Index;
                }
            }

            Assert.GreaterOrEqual(start, 0);
            Assert.GreaterOrEqual(exit, 0);
            Assert.AreNotEqual(start, exit);
            Assert.AreEqual(maxHops, layout.Rooms[exit].Hops);
        }

        [Test]
        public void Markers_SitOnFloor_NeverShareACell_AndSpawnsStayOutOfTheStartRoom()
        {
            for (var seed = 1; seed <= 15; seed++)
            {
                var layout = DungeonGenerator.Generate(Settings(), seed);
                var used = new HashSet<int>();
                var hasStart = false;
                var hasExit = false;
                foreach (var marker in layout.Markers)
                {
                    Assert.IsTrue(layout.IsFloor(marker.X, marker.Y));
                    Assert.IsTrue(used.Add(marker.Y * layout.Width + marker.X), "Two markers in one cell (seed " + seed + ")");
                    Assert.GreaterOrEqual(marker.Turn, 0);
                    Assert.Less(marker.Turn, 4);
                    hasStart |= marker.Kind == DungeonMarkerKind.Start;
                    hasExit |= marker.Kind == DungeonMarkerKind.Exit;
                    if (marker.Kind == DungeonMarkerKind.Spawn)
                    {
                        Assert.AreNotEqual(DungeonRoomKind.Start, layout.Rooms[marker.Room].Kind);
                    }
                }

                Assert.IsTrue(hasStart && hasExit, "Seed " + seed);
            }
        }

        [Test]
        public void Densities_ControlHowManyMarkersAppear()
        {
            var none = Settings();
            none.SpawnDensity = 0f;
            none.PropDensity = 0f;
            var layout = DungeonGenerator.Generate(none, 3);

            foreach (var marker in layout.Markers)
            {
                Assert.AreNotEqual(DungeonMarkerKind.Spawn, marker.Kind);
                Assert.AreNotEqual(DungeonMarkerKind.Prop, marker.Kind);
            }
        }

        [Test]
        public void ATinyMap_FitsFewerRoomsWithoutFailing()
        {
            var settings = new DungeonSettings { Width = 12, Height = 12, RoomCount = 20, MinRoomSize = 5, MaxRoomSize = 8, RoomSpacing = 4 };

            var layout = DungeonGenerator.Generate(settings, 1);

            Assert.Less(layout.Rooms.Count, 20);
            Assert.DoesNotThrow(() => DungeonGenerator.Generate(settings, -5));
        }

        [Test]
        public void OneRoomOnly_IsNotASuccess()
        {
            var settings = new DungeonSettings { Width = 14, Height = 14, RoomCount = 6, MinRoomSize = 8, MaxRoomSize = 10, RoomSpacing = 5 };

            var layout = DungeonGenerator.Generate(settings, 1);

            Assert.IsFalse(layout.Success);
            Assert.AreEqual(0, layout.Connections.Count);
        }

        [Test]
        public void Clamped_KeepsEveryValueInRange()
        {
            var clamped = new DungeonSettings { Width = 5000, Height = -3, RoomCount = 0, MinRoomSize = 50, MaxRoomSize = 2, RoomSpacing = 0, CorridorWidth = 99, LoopChance = 7f }.Clamped();

            Assert.AreEqual(DungeonSettings.MaxSide, clamped.Width);
            Assert.AreEqual(10, clamped.Height);
            Assert.AreEqual(2, clamped.RoomCount);
            Assert.GreaterOrEqual(clamped.MaxRoomSize, clamped.MinRoomSize);
            Assert.AreEqual(1, clamped.RoomSpacing);
            Assert.AreEqual(4, clamped.CorridorWidth);
            Assert.AreEqual(1f, clamped.LoopChance);
        }

        [Test]
        public void ANullSettings_UsesTheDefaults()
        {
            Assert.IsTrue(DungeonGenerator.Generate(null, 1).Success);
        }
    }
}
