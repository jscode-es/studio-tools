using System;
using UnityEngine;

namespace Studio.Runtime.LevelDesign.Dungeons
{
    /// <summary>
    /// Builds a dungeon from a <see cref="DungeonKit"/>. It works in the editor (Generate in the Inspector, one Undo
    /// step) and in a running game (<see cref="Build"/> with any seed). The dungeon lies along +X and +Z from this
    /// object, one cell per <see cref="DungeonKit.CellSize"/> metres.
    /// </summary>
    [AddComponentMenu("Studio/Level Design/Dungeon Builder")]
    public sealed class DungeonBuilder : MonoBehaviour
    {
        public const string ContainerName = "Dungeon (generated)";

        [SerializeField] private DungeonSettings _settings = new DungeonSettings();
        [SerializeField] private int _seed = 1234;
        [SerializeField] private DungeonKit _kit;

        [Tooltip("Builds the dungeon when the game starts.")]
        [SerializeField] private bool _buildOnStart;

        [Tooltip("With Build On Start: use a different seed every time.")]
        [SerializeField] private bool _randomSeedOnStart;

        [Tooltip("Draws the rooms and corridors in the Scene view while this object is selected.")]
        [SerializeField] private bool _drawLayout = true;

        private DungeonLayout _layout;
        private DungeonLayout _preview;
        private string _previewKey;

        /// <summary>Raised after a dungeon was built.</summary>
        public event Action<DungeonLayout> Built;

        public DungeonSettings Settings => _settings;

        public int Seed
        {
            get => _seed;
            set => _seed = value;
        }

        public DungeonKit Kit
        {
            get => _kit;
            set => _kit = value;
        }

        /// <summary>The layout of the last dungeon built, or null before the first one.</summary>
        public DungeonLayout Layout => _layout;

        public float CellSize => _kit != null && _kit.CellSize > 0.1f ? _kit.CellSize : 4f;

        private void Start()
        {
            if (!_buildOnStart || !Application.isPlaying)
            {
                return;
            }

            if (_randomSeedOnStart)
            {
                _seed = UnityEngine.Random.Range(1, int.MaxValue);
            }

            Build();
        }

        /// <summary>
        /// Generates the layout for the current settings and seed and builds it, replacing any dungeon built before.
        /// <paramref name="spawn"/> creates the objects (the editor passes one that keeps prefab links); the default is
        /// <see cref="UnityEngine.Object.Instantiate(UnityEngine.Object, Transform)"/>.
        /// </summary>
        public DungeonLayout Build(Func<GameObject, Transform, GameObject> spawn = null, bool clearExisting = true)
        {
            if (_kit == null || !_kit.IsUsable)
            {
                throw new InvalidOperationException("The dungeon kit is missing, or has no floor or no wall.");
            }

            if (clearExisting)
            {
                Clear();
            }

            _layout = DungeonGenerator.Generate(_settings, _seed);
            BuildObjects(_layout, spawn ?? DefaultSpawn);
            Built?.Invoke(_layout);
            return _layout;
        }

        /// <summary>Removes the dungeon built before, if any.</summary>
        public void Clear()
        {
            var container = FindContainer();
            if (container == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(container.gameObject);
            }
            else
            {
                DestroyImmediate(container.gameObject);
            }

            _layout = null;
        }

        /// <summary>The object that holds the built dungeon, or null.</summary>
        public Transform FindContainer()
        {
            return transform.Find(ContainerName);
        }

        /// <summary>The middle of a cell, in the dungeon's own space.</summary>
        public Vector3 CellCenterLocal(int x, int y)
        {
            var size = CellSize;
            return new Vector3((x + 0.5f) * size, 0f, (y + 0.5f) * size);
        }

        public Vector3 CellCenterWorld(int x, int y)
        {
            return transform.TransformPoint(CellCenterLocal(x, y));
        }

        /// <summary>Where the start marker is, in world space. False before a dungeon has been built.</summary>
        public bool TryGetStartPosition(out Vector3 position)
        {
            return TryGetMarkerPosition(DungeonMarkerKind.Start, out position);
        }

        public bool TryGetExitPosition(out Vector3 position)
        {
            return TryGetMarkerPosition(DungeonMarkerKind.Exit, out position);
        }

        private bool TryGetMarkerPosition(DungeonMarkerKind kind, out Vector3 position)
        {
            position = default;
            if (_layout == null)
            {
                return false;
            }

            foreach (var marker in _layout.Markers)
            {
                if (marker.Kind == kind)
                {
                    position = CellCenterWorld(marker.X, marker.Y);
                    return true;
                }
            }

            return false;
        }

        /// <summary>The layout the current settings and seed would give. Cached, so the Inspector can ask every frame.</summary>
        public DungeonLayout GetPreview()
        {
            var key = JsonUtility.ToJson(_settings) + "|" + _seed;
            if (_preview == null || key != _previewKey)
            {
                _preview = DungeonGenerator.Generate(_settings, _seed);
                _previewKey = key;
            }

            return _preview;
        }

        private static GameObject DefaultSpawn(GameObject prefab, Transform parent)
        {
            return Instantiate(prefab, parent);
        }

        private void BuildObjects(DungeonLayout layout, Func<GameObject, Transform, GameObject> spawn)
        {
            var size = _kit.CellSize;
            var container = new GameObject(ContainerName).transform;
            container.SetParent(transform, false);

            var floors = Group(container, "Floors");
            var walls = Group(container, "Walls");
            var doors = Group(container, "Doors");
            var ceilings = _kit.Ceiling != null ? Group(container, "Ceilings") : null;
            var markers = Group(container, "Markers");

            for (var y = 0; y < layout.Height; y++)
            {
                for (var x = 0; x < layout.Width; x++)
                {
                    if (!layout.IsFloor(x, y))
                    {
                        continue;
                    }

                    var center = CellCenterLocal(x, y);
                    Place(spawn, _kit.Floor, floors, center, Quaternion.identity);
                    if (ceilings != null)
                    {
                        Place(spawn, _kit.Ceiling, ceilings, center + Vector3.up * _kit.WallHeight, Quaternion.identity);
                    }
                }
            }

            foreach (var edge in layout.Edges)
            {
                var prefab = edge.Kind == DungeonEdgeKind.Door ? _kit.Door : _kit.Wall;
                if (prefab == null)
                {
                    continue;
                }

                var step = DungeonGenerator.StepOf(edge.Side);
                var direction = new Vector3(step.x, 0f, step.y);
                var position = CellCenterLocal(edge.X, edge.Y) + direction * (size * 0.5f);
                Place(spawn, prefab, edge.Kind == DungeonEdgeKind.Door ? doors : walls, position, Quaternion.LookRotation(-direction, Vector3.up));
            }

            foreach (var marker in layout.Markers)
            {
                GameObject prefab;
                switch (marker.Kind)
                {
                    case DungeonMarkerKind.Start:
                        prefab = _kit.StartMarker;
                        break;
                    case DungeonMarkerKind.Exit:
                        prefab = _kit.ExitMarker;
                        break;
                    case DungeonMarkerKind.Spawn:
                        prefab = _kit.SpawnMarker;
                        break;
                    default:
                        prefab = _kit.PickProp(marker.Variant);
                        break;
                }

                if (prefab != null)
                {
                    Place(spawn, prefab, markers, CellCenterLocal(marker.X, marker.Y), Quaternion.Euler(0f, marker.Turn * 90f, 0f));
                }
            }
        }

        private static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static void Place(Func<GameObject, Transform, GameObject> spawn, GameObject prefab, Transform parent, Vector3 position, Quaternion rotation)
        {
            var instance = spawn(prefab, parent);
            if (instance != null)
            {
                instance.transform.SetLocalPositionAndRotation(position, rotation);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!_drawLayout)
            {
                return;
            }

            var layout = GetPreview();
            var size = CellSize;
            var previous = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;

            Gizmos.color = new Color(0.55f, 0.55f, 0.6f, 0.35f);
            for (var y = 0; y < layout.Height; y++)
            {
                for (var x = 0; x < layout.Width; x++)
                {
                    if (layout.Cells[x, y] == DungeonCellKind.Corridor)
                    {
                        Gizmos.DrawCube(CellCenterLocal(x, y), new Vector3(size * 0.9f, 0.05f, size * 0.9f));
                    }
                }
            }

            foreach (var room in layout.Rooms)
            {
                var rect = room.Rect;
                Gizmos.color = room.Kind == DungeonRoomKind.Start
                    ? new Color(0.3f, 0.9f, 0.4f)
                    : room.Kind == DungeonRoomKind.Exit ? new Color(0.95f, 0.35f, 0.3f) : new Color(0.35f, 0.65f, 1f);
                var center = new Vector3((rect.X + rect.Width * 0.5f) * size, 0.05f, (rect.Y + rect.Height * 0.5f) * size);
                Gizmos.DrawWireCube(center, new Vector3(rect.Width * size, 0.1f, rect.Height * size));
            }

            Gizmos.matrix = previous;
        }
    }
}
