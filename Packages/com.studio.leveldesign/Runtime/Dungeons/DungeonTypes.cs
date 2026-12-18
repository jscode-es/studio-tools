using System;

namespace Studio.Runtime.LevelDesign.Dungeons
{
    public enum DungeonCellKind : byte
    {
        Empty,
        Room,
        Corridor,
    }

    public enum DungeonRoomKind
    {
        Normal,

        /// <summary>Where the player begins.</summary>
        Start,

        /// <summary>The room furthest from the start, counted in rooms to cross.</summary>
        Exit,
    }

    /// <summary>The side of a cell an edge sits on. North is +Z and East is +X in the dungeon's own space.</summary>
    public enum DungeonSide
    {
        North,
        East,
        South,
        West,
    }

    public enum DungeonEdgeKind
    {
        Wall,
        Door,
    }

    public enum DungeonMarkerKind
    {
        Start,
        Exit,
        Spawn,
        Prop,
    }

    /// <summary>A rectangle of cells. <see cref="Y"/> counts along Z.</summary>
    public readonly struct DungeonRect
    {
        public DungeonRect(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public int X { get; }

        public int Y { get; }

        public int Width { get; }

        public int Height { get; }

        /// <summary>One past the last column.</summary>
        public int Right => X + Width;

        /// <summary>One past the last row.</summary>
        public int Top => Y + Height;

        public int Area => Width * Height;

        public int CenterX => X + Width / 2;

        public int CenterY => Y + Height / 2;

        public bool Contains(int x, int y)
        {
            return x >= X && x < Right && y >= Y && y < Top;
        }

        /// <summary>True when the two rectangles are closer than <paramref name="margin"/> cells (or overlap).</summary>
        public bool IsCloserThan(DungeonRect other, int margin)
        {
            return X - margin < other.Right && Right + margin > other.X && Y - margin < other.Top && Top + margin > other.Y;
        }
    }

    public sealed class DungeonRoom
    {
        public DungeonRoom(int index, DungeonRect rect)
        {
            Index = index;
            Rect = rect;
        }

        public int Index { get; }

        public DungeonRect Rect { get; }

        public DungeonRoomKind Kind { get; internal set; }

        /// <summary>Rooms to cross from the start room to get here.</summary>
        public int Hops { get; internal set; }
    }

    /// <summary>Two rooms joined by a corridor.</summary>
    public readonly struct DungeonConnection
    {
        public DungeonConnection(int from, int to)
        {
            From = from;
            To = to;
        }

        public int From { get; }

        public int To { get; }
    }

    /// <summary>
    /// A wall or a door on one side of a floor cell. A door always belongs to the room cell it opens from, so the
    /// prefab can face into the room.
    /// </summary>
    public readonly struct DungeonEdge
    {
        public DungeonEdge(int x, int y, DungeonSide side, DungeonEdgeKind kind)
        {
            X = x;
            Y = y;
            Side = side;
            Kind = kind;
        }

        public int X { get; }

        public int Y { get; }

        public DungeonSide Side { get; }

        public DungeonEdgeKind Kind { get; }
    }

    /// <summary>A place for something that is not architecture: the start, the exit, an enemy or a prop.</summary>
    public readonly struct DungeonMarker
    {
        public DungeonMarker(DungeonMarkerKind kind, int x, int y, int room, int variant, int turn)
        {
            Kind = kind;
            X = x;
            Y = y;
            Room = room;
            Variant = variant;
            Turn = turn;
        }

        public DungeonMarkerKind Kind { get; }

        public int X { get; }

        public int Y { get; }

        public int Room { get; }

        /// <summary>A number from the seed, to pick between several prefabs of a kind.</summary>
        public int Variant { get; }

        /// <summary>Quarter turns (0 to 3) around the vertical axis.</summary>
        public int Turn { get; }
    }

    /// <summary>The numbers that shape a dungeon. The same settings and seed always make the same dungeon.</summary>
    [Serializable]
    public sealed class DungeonSettings
    {
        public const int MaxSide = 200;
        public const int MaxRooms = 64;

        [UnityEngine.Tooltip("Size of the map in cells.")]
        public int Width = 40;

        public int Height = 40;

        [UnityEngine.Tooltip("How many rooms to try to place. Fewer fit when the map is small.")]
        public int RoomCount = 8;

        public int MinRoomSize = 4;

        public int MaxRoomSize = 9;

        [UnityEngine.Tooltip("Empty cells kept between two rooms.")]
        public int RoomSpacing = 3;

        [UnityEngine.Tooltip("Width of the corridors in cells.")]
        public int CorridorWidth = 1;

        [UnityEngine.Range(0f, 1f)]
        [UnityEngine.Tooltip("Chance of an extra corridor that makes a loop. Zero gives a tree: one way between any two rooms.")]
        public float LoopChance = 0.2f;

        [UnityEngine.Range(0f, 0.5f)]
        [UnityEngine.Tooltip("Enemy spawn points per cell of every room except the start.")]
        public float SpawnDensity = 0.02f;

        [UnityEngine.Range(0f, 0.5f)]
        [UnityEngine.Tooltip("Props per cell along the walls of every room.")]
        public float PropDensity = 0.05f;

        /// <summary>A copy with every value inside the range the generator supports.</summary>
        public DungeonSettings Clamped()
        {
            var min = Math.Max(3, Math.Min(MinRoomSize, 30));
            return new DungeonSettings
            {
                Width = Math.Max(10, Math.Min(Width, MaxSide)),
                Height = Math.Max(10, Math.Min(Height, MaxSide)),
                RoomCount = Math.Max(2, Math.Min(RoomCount, MaxRooms)),
                MinRoomSize = min,
                MaxRoomSize = Math.Max(min, Math.Min(MaxRoomSize, 40)),
                RoomSpacing = Math.Max(1, Math.Min(RoomSpacing, 10)),
                CorridorWidth = Math.Max(1, Math.Min(CorridorWidth, 4)),
                LoopChance = Math.Max(0f, Math.Min(LoopChance, 1f)),
                SpawnDensity = Math.Max(0f, Math.Min(SpawnDensity, 0.5f)),
                PropDensity = Math.Max(0f, Math.Min(PropDensity, 0.5f)),
            };
        }
    }
}
