using System.Collections.Generic;

namespace Studio.Runtime.LevelDesign.Dungeons
{
    /// <summary>
    /// A generated dungeon as data: which cells are floor, the rooms, the walls and doors around them, and where
    /// things go. Cells are indexed [x, y], with y running along Z.
    /// </summary>
    public sealed class DungeonLayout
    {
        private readonly List<DungeonRoom> _rooms = new List<DungeonRoom>();
        private readonly List<DungeonConnection> _connections = new List<DungeonConnection>();
        private readonly List<DungeonEdge> _edges = new List<DungeonEdge>();
        private readonly List<DungeonMarker> _markers = new List<DungeonMarker>();

        internal DungeonLayout(int width, int height, int seed)
        {
            Width = width;
            Height = height;
            Seed = seed;
            Cells = new DungeonCellKind[width, height];
            RoomIds = new int[width, height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    RoomIds[x, y] = -1;
                }
            }
        }

        public int Width { get; }

        public int Height { get; }

        public int Seed { get; }

        public DungeonCellKind[,] Cells { get; }

        /// <summary>The index of the room a cell belongs to, or -1 for corridors and empty cells.</summary>
        public int[,] RoomIds { get; }

        public IReadOnlyList<DungeonRoom> Rooms => _rooms;

        public IReadOnlyList<DungeonConnection> Connections => _connections;

        public IReadOnlyList<DungeonEdge> Edges => _edges;

        public IReadOnlyList<DungeonMarker> Markers => _markers;

        /// <summary>True when there are at least two rooms, so the dungeon has somewhere to go.</summary>
        public bool Success => _rooms.Count >= 2;

        public int FloorCount { get; private set; }

        public bool InBounds(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Width && y < Height;
        }

        public bool IsFloor(int x, int y)
        {
            return InBounds(x, y) && Cells[x, y] != DungeonCellKind.Empty;
        }

        internal DungeonRoom AddRoom(DungeonRect rect)
        {
            var room = new DungeonRoom(_rooms.Count, rect);
            _rooms.Add(room);
            return room;
        }

        internal void AddConnection(int from, int to) => _connections.Add(new DungeonConnection(from, to));

        internal void AddEdge(DungeonEdge edge) => _edges.Add(edge);

        internal void AddMarker(DungeonMarker marker) => _markers.Add(marker);

        internal void SetFloor(int x, int y, DungeonCellKind kind, int roomId)
        {
            if (Cells[x, y] == DungeonCellKind.Empty)
            {
                FloorCount++;
            }

            Cells[x, y] = kind;
            RoomIds[x, y] = roomId;
        }
    }
}
