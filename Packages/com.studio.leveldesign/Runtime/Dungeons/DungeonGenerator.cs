using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.LevelDesign.Dungeons
{
    /// <summary>
    /// Makes a dungeon of rooms joined by corridors, from settings and a seed. It is plain code with no scene, so the
    /// same seed gives the same dungeon in the editor and in a build.
    /// </summary>
    /// <remarks>
    /// Rooms are placed at random without touching each other. A minimum spanning tree joins them all (so every room
    /// can be reached), and a few extra corridors make loops. Corridors are L-shaped, from the middle of one room to
    /// the middle of the other; a door opens wherever one crosses a room's boundary.
    /// </remarks>
    public static class DungeonGenerator
    {
        private const int AttemptsPerRoom = 40;

        private static readonly int[] s_sideX = { 0, 1, 0, -1 };
        private static readonly int[] s_sideY = { 1, 0, -1, 0 };

        public static DungeonLayout Generate(DungeonSettings settings, int seed)
        {
            var s = (settings ?? new DungeonSettings()).Clamped();
            var random = new System.Random(seed);
            var layout = new DungeonLayout(s.Width, s.Height, seed);

            PlaceRooms(layout, s, random);
            CarveRooms(layout);

            var doors = new Dictionary<long, DungeonEdge>();
            if (layout.Rooms.Count >= 2)
            {
                Connect(layout, s, random);
                foreach (var connection in layout.Connections)
                {
                    CarveCorridor(layout, s, random, connection, doors);
                }

                Classify(layout);
            }

            BuildEdges(layout, doors);
            PlaceMarkers(layout, s, random, doors);
            return layout;
        }

        // ---- Rooms ----

        private static void PlaceRooms(DungeonLayout layout, DungeonSettings s, System.Random random)
        {
            var attempts = s.RoomCount * AttemptsPerRoom;
            for (var attempt = 0; attempt < attempts && layout.Rooms.Count < s.RoomCount; attempt++)
            {
                var width = random.Next(s.MinRoomSize, s.MaxRoomSize + 1);
                var height = random.Next(s.MinRoomSize, s.MaxRoomSize + 1);
                var maxX = s.Width - width - 1;
                var maxY = s.Height - height - 1;
                if (maxX < 1 || maxY < 1)
                {
                    continue;
                }

                var rect = new DungeonRect(random.Next(1, maxX + 1), random.Next(1, maxY + 1), width, height);
                var free = true;
                foreach (var room in layout.Rooms)
                {
                    if (rect.IsCloserThan(room.Rect, s.RoomSpacing))
                    {
                        free = false;
                        break;
                    }
                }

                if (free)
                {
                    layout.AddRoom(rect);
                }
            }
        }

        private static void CarveRooms(DungeonLayout layout)
        {
            foreach (var room in layout.Rooms)
            {
                var rect = room.Rect;
                for (var y = rect.Y; y < rect.Top; y++)
                {
                    for (var x = rect.X; x < rect.Right; x++)
                    {
                        layout.SetFloor(x, y, DungeonCellKind.Room, room.Index);
                    }
                }
            }
        }

        // ---- Connections ----

        private struct Pair
        {
            public int Distance;
            public int A;
            public int B;
        }

        private static int Distance(DungeonRoom a, DungeonRoom b)
        {
            return Math.Abs(a.Rect.CenterX - b.Rect.CenterX) + Math.Abs(a.Rect.CenterY - b.Rect.CenterY);
        }

        private static void Connect(DungeonLayout layout, DungeonSettings s, System.Random random)
        {
            var rooms = layout.Rooms;
            var count = rooms.Count;
            var inTree = new bool[count];
            var joined = new HashSet<int>();
            inTree[0] = true;

            for (var step = 1; step < count; step++)
            {
                var best = int.MaxValue;
                var bestA = -1;
                var bestB = -1;
                for (var i = 0; i < count; i++)
                {
                    if (!inTree[i])
                    {
                        continue;
                    }

                    for (var j = 0; j < count; j++)
                    {
                        if (inTree[j])
                        {
                            continue;
                        }

                        var distance = Distance(rooms[i], rooms[j]);
                        if (distance < best)
                        {
                            best = distance;
                            bestA = i;
                            bestB = j;
                        }
                    }
                }

                inTree[bestB] = true;
                layout.AddConnection(bestA, bestB);
                joined.Add(Math.Min(bestA, bestB) * count + Math.Max(bestA, bestB));
            }

            var extras = new List<Pair>();
            for (var i = 0; i < count; i++)
            {
                for (var j = i + 1; j < count; j++)
                {
                    if (!joined.Contains(i * count + j))
                    {
                        extras.Add(new Pair { Distance = Distance(rooms[i], rooms[j]), A = i, B = j });
                    }
                }
            }

            extras.Sort((x, y) =>
            {
                var byDistance = x.Distance.CompareTo(y.Distance);
                if (byDistance != 0)
                {
                    return byDistance;
                }

                var byA = x.A.CompareTo(y.A);
                return byA != 0 ? byA : x.B.CompareTo(y.B);
            });

            var allowed = Math.Max(1, count / 2);
            var added = 0;
            foreach (var pair in extras)
            {
                if (added < allowed && random.NextDouble() < s.LoopChance)
                {
                    layout.AddConnection(pair.A, pair.B);
                    added++;
                }
            }
        }

        // ---- Corridors ----

        private static void CarveCorridor(DungeonLayout layout, DungeonSettings s, System.Random random, DungeonConnection connection, Dictionary<long, DungeonEdge> doors)
        {
            var a = layout.Rooms[connection.From].Rect;
            var b = layout.Rooms[connection.To].Rect;
            var start = new Vector2Int(a.CenterX, a.CenterY);
            var end = new Vector2Int(b.CenterX, b.CenterY);
            var horizontalFirst = random.Next(2) == 0;
            var corner = horizontalFirst ? new Vector2Int(end.x, start.y) : new Vector2Int(start.x, end.y);

            var low = -((s.CorridorWidth - 1) / 2);
            var high = s.CorridorWidth / 2;

            CarveSegment(layout, start, corner, low, high);
            CarveSegment(layout, corner, end, low, high);

            var path = new List<Vector2Int>();
            AddLine(path, start, corner);
            AddLine(path, corner, end);
            FindDoors(layout, path, low, high, doors);
        }

        private static void AddLine(List<Vector2Int> path, Vector2Int from, Vector2Int to)
        {
            var step = new Vector2Int(Math.Sign(to.x - from.x), Math.Sign(to.y - from.y));
            var cell = from;
            if (path.Count == 0)
            {
                path.Add(cell);
            }

            while (cell != to)
            {
                cell += step;
                path.Add(cell);
            }
        }

        private static void CarveSegment(DungeonLayout layout, Vector2Int from, Vector2Int to, int low, int high)
        {
            if (from == to)
            {
                return;
            }

            var horizontal = from.y == to.y;
            var step = new Vector2Int(Math.Sign(to.x - from.x), Math.Sign(to.y - from.y));
            var cell = from;
            while (true)
            {
                // Inside a room the corridor is just the room: widening it there would only hug the room's walls.
                for (var lane = low; lane <= high && layout.RoomIds[cell.x, cell.y] < 0; lane++)
                {
                    var x = horizontal ? cell.x : cell.x + lane;
                    var y = horizontal ? cell.y + lane : cell.y;
                    if (layout.InBounds(x, y) && layout.Cells[x, y] == DungeonCellKind.Empty)
                    {
                        layout.SetFloor(x, y, DungeonCellKind.Corridor, -1);
                    }
                }

                if (cell == to)
                {
                    break;
                }

                cell += step;
            }
        }

        private static bool IsOfArea(DungeonLayout layout, int x, int y, int room)
        {
            if (!layout.InBounds(x, y))
            {
                return false;
            }

            return room < 0 ? layout.Cells[x, y] == DungeonCellKind.Corridor : layout.RoomIds[x, y] == room;
        }

        /// <summary>A door opens everywhere the corridor's lanes go from a room cell to a corridor cell, or back.</summary>
        private static void FindDoors(DungeonLayout layout, List<Vector2Int> path, int low, int high, Dictionary<long, DungeonEdge> doors)
        {
            for (var i = 1; i < path.Count; i++)
            {
                var previous = path[i - 1];
                var current = path[i];
                var previousRoom = layout.RoomIds[previous.x, previous.y];
                var currentRoom = layout.RoomIds[current.x, current.y];
                if (previousRoom == currentRoom || (previousRoom >= 0 && currentRoom >= 0))
                {
                    continue;
                }

                var direction = current - previous;
                var across = new Vector2Int(direction.y, direction.x);
                for (var lane = low; lane <= high; lane++)
                {
                    var from = previous + across * lane;
                    var to = current + across * lane;
                    if (!IsOfArea(layout, from.x, from.y, previousRoom) || !IsOfArea(layout, to.x, to.y, currentRoom))
                    {
                        continue;
                    }

                    var side = SideOf(direction);
                    var edge = previousRoom >= 0
                        ? new DungeonEdge(from.x, from.y, side, DungeonEdgeKind.Door)
                        : new DungeonEdge(to.x, to.y, Opposite(side), DungeonEdgeKind.Door);
                    doors[EdgeKey(layout, from.x, from.y, side)] = edge;
                }
            }
        }

        private static DungeonSide SideOf(Vector2Int direction)
        {
            if (direction.x > 0)
            {
                return DungeonSide.East;
            }

            if (direction.x < 0)
            {
                return DungeonSide.West;
            }

            return direction.y > 0 ? DungeonSide.North : DungeonSide.South;
        }

        public static DungeonSide Opposite(DungeonSide side)
        {
            return (DungeonSide)(((int)side + 2) % 4);
        }

        /// <summary>The direction a side faces, as a step in cells (x, y).</summary>
        public static Vector2Int StepOf(DungeonSide side)
        {
            return new Vector2Int(s_sideX[(int)side], s_sideY[(int)side]);
        }

        /// <summary>One number for the edge between a cell and its neighbour, the same from either side.</summary>
        private static long EdgeKey(DungeonLayout layout, int x, int y, DungeonSide side)
        {
            switch (side)
            {
                case DungeonSide.East:
                    return ((long)y * layout.Width + x) * 2;
                case DungeonSide.West:
                    return ((long)y * layout.Width + (x - 1)) * 2;
                case DungeonSide.North:
                    return ((long)y * layout.Width + x) * 2 + 1;
                default:
                    return ((long)(y - 1) * layout.Width + x) * 2 + 1;
            }
        }

        private static void Classify(DungeonLayout layout)
        {
            var rooms = layout.Rooms;
            var hops = new int[rooms.Count];
            for (var i = 0; i < hops.Length; i++)
            {
                hops[i] = -1;
            }

            hops[0] = 0;
            var queue = new Queue<int>();
            queue.Enqueue(0);
            while (queue.Count > 0)
            {
                var room = queue.Dequeue();
                foreach (var connection in layout.Connections)
                {
                    var other = connection.From == room ? connection.To : connection.To == room ? connection.From : -1;
                    if (other >= 0 && hops[other] < 0)
                    {
                        hops[other] = hops[room] + 1;
                        queue.Enqueue(other);
                    }
                }
            }

            var exit = 0;
            for (var i = 0; i < rooms.Count; i++)
            {
                rooms[i].Hops = Math.Max(0, hops[i]);
                if (hops[i] > hops[exit])
                {
                    exit = i;
                }
            }

            rooms[0].Kind = DungeonRoomKind.Start;
            if (exit != 0)
            {
                rooms[exit].Kind = DungeonRoomKind.Exit;
            }
        }

        // ---- Walls and doors ----

        private static void BuildEdges(DungeonLayout layout, Dictionary<long, DungeonEdge> doors)
        {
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
                        var side = (DungeonSide)i;
                        var nx = x + s_sideX[i];
                        var ny = y + s_sideY[i];
                        if (!layout.IsFloor(nx, ny))
                        {
                            layout.AddEdge(new DungeonEdge(x, y, side, DungeonEdgeKind.Wall));
                        }
                        else if (side == DungeonSide.East || side == DungeonSide.North)
                        {
                            if (doors.TryGetValue(EdgeKey(layout, x, y, side), out var door))
                            {
                                layout.AddEdge(door);
                            }
                            else if (layout.RoomIds[x, y] != layout.RoomIds[nx, ny])
                            {
                                layout.AddEdge(new DungeonEdge(x, y, side, DungeonEdgeKind.Wall));
                            }
                        }
                    }
                }
            }
        }

        // ---- Markers ----

        private static void PlaceMarkers(DungeonLayout layout, DungeonSettings s, System.Random random, Dictionary<long, DungeonEdge> doors)
        {
            if (layout.Rooms.Count == 0)
            {
                return;
            }

            var taken = new HashSet<long>();
            foreach (var door in doors.Values)
            {
                var step = StepOf(door.Side);
                taken.Add(CellKey(layout, door.X, door.Y));
                taken.Add(CellKey(layout, door.X + step.x, door.Y + step.y));
            }

            foreach (var room in layout.Rooms)
            {
                if (room.Kind == DungeonRoomKind.Start)
                {
                    AddMarker(layout, random, DungeonMarkerKind.Start, room.Rect.CenterX, room.Rect.CenterY, room.Index, taken);
                }
                else if (room.Kind == DungeonRoomKind.Exit)
                {
                    AddMarker(layout, random, DungeonMarkerKind.Exit, room.Rect.CenterX, room.Rect.CenterY, room.Index, taken);
                }
            }

            foreach (var room in layout.Rooms)
            {
                if (room.Kind == DungeonRoomKind.Start)
                {
                    continue;
                }

                PlaceInRoom(layout, random, room, s.SpawnDensity, DungeonMarkerKind.Spawn, false, taken);
            }

            foreach (var room in layout.Rooms)
            {
                PlaceInRoom(layout, random, room, s.PropDensity, DungeonMarkerKind.Prop, true, taken);
            }
        }

        private static long CellKey(DungeonLayout layout, int x, int y)
        {
            return (long)y * layout.Width + x;
        }

        private static void AddMarker(DungeonLayout layout, System.Random random, DungeonMarkerKind kind, int x, int y, int room, HashSet<long> taken)
        {
            taken.Add(CellKey(layout, x, y));
            layout.AddMarker(new DungeonMarker(kind, x, y, room, random.Next(0, 10000), random.Next(0, 4)));
        }

        private static void PlaceInRoom(DungeonLayout layout, System.Random random, DungeonRoom room, float density, DungeonMarkerKind kind, bool alongWalls, HashSet<long> taken)
        {
            var count = Mathf.RoundToInt(room.Rect.Area * density);
            if (count <= 0)
            {
                return;
            }

            var rect = room.Rect;
            var candidates = new List<Vector2Int>();
            for (var y = rect.Y; y < rect.Top; y++)
            {
                for (var x = rect.X; x < rect.Right; x++)
                {
                    var onWall = x == rect.X || x == rect.Right - 1 || y == rect.Y || y == rect.Top - 1;
                    if (onWall == alongWalls && !taken.Contains(CellKey(layout, x, y)))
                    {
                        candidates.Add(new Vector2Int(x, y));
                    }
                }
            }

            for (var i = candidates.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var swap = candidates[i];
                candidates[i] = candidates[j];
                candidates[j] = swap;
            }

            for (var i = 0; i < count && i < candidates.Count; i++)
            {
                AddMarker(layout, random, kind, candidates[i].x, candidates[i].y, room.Index, taken);
            }
        }
    }
}
