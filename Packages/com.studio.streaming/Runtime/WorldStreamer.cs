using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Studio.Runtime.Streaming
{
    /// <summary>
    /// Loads and unloads the cells of a <see cref="StreamingWorld"/> around a focus (usually the player): cells within a
    /// layer's load radius are loaded as additive scenes, nearest and in the direction of travel first, a few at a time, and
    /// unloaded again beyond the larger unload radius. It works on the native <see cref="SceneManager"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/World/World Streamer")]
    public sealed class WorldStreamer : MonoBehaviour
    {
        /// <summary>What is happening to a cell layer's scene.</summary>
        public enum CellState
        {
            Loading,
            Loaded,
            Unloading
        }

        /// <summary>A cell layer and what is happening to it, for the editor map and the Debug Console.</summary>
        public readonly struct CellInfo
        {
            public CellInfo(CellLayerKey key, CellState state, string scenePath)
            {
                Key = key;
                State = state;
                ScenePath = scenePath;
            }

            public CellLayerKey Key { get; }

            public CellState State { get; }

            public string ScenePath { get; }
        }

        private sealed class Entry
        {
            public CellState State;
            public string Path;
            public Scene Scene;
        }

        [Tooltip("The streamed world to load cells from.")]
        [SerializeField]
        private StreamingWorld _world;

        [Tooltip("What the world streams around: the player, or the camera of a fly-through. Its position is read, never changed (except by the floating origin).")]
        [SerializeField]
        private Transform _focus;

        [Tooltip("Seconds between two decisions about what to load and unload.")]
        [Min(0.05f)]
        [SerializeField]
        private float _updateInterval = 0.25f;

        [Tooltip("Moves the world back towards the origin when the focus gets far from it, so physics and the camera do not jitter. Needs the player and camera to be listed below or to be in a cell scene.")]
        [SerializeField]
        private bool _floatingOrigin;

        [Tooltip("Distance from the origin, in metres, at which the floating origin recentres the world.")]
        [Min(100f)]
        [SerializeField]
        private float _originThreshold = 4000f;

        [Tooltip("Objects outside the cell scenes that must move with the world when the origin shifts: the player, the camera rig, effects. The focus's root object is always included.")]
        [SerializeField]
        private List<Transform> _shiftedWithOrigin = new List<Transform>();

        [Tooltip("Draw the cells and the load radius in the Scene view (and the Game view with Gizmos on).")]
        [SerializeField]
        private bool _drawGizmos = true;

        private readonly Dictionary<CellLayerKey, Entry> _entries = new Dictionary<CellLayerKey, Entry>();
        private readonly HashSet<CellLayerKey> _loaded = new HashSet<CellLayerKey>();
        private readonly HashSet<CellLayerKey> _loading = new HashSet<CellLayerKey>();
        private readonly HashSet<CellLayerKey> _ignored = new HashSet<CellLayerKey>();
        private readonly HashSet<CellLayerKey> _failed = new HashSet<CellLayerKey>();
        private WorldLayout _layout;
        private float _timer;
        private Vector3 _lastFocus;
        private bool _hasLastFocus;
        private float _lastFocusTime;
        private Vector2 _direction;
        private Vector3 _originOffset;
        private bool _initialReported;

        /// <summary>The streamer in the scene, or null.</summary>
        public static WorldStreamer Active { get; private set; }

        /// <summary>Turn streaming off to freeze the cells as they are (the Debug Console does it).</summary>
        public bool Streaming { get; set; } = true;

        public StreamingWorld World => _world;

        public Transform Focus
        {
            get => _focus;
            set => _focus = value;
        }

        public int LoadedCount => _loaded.Count;

        public int LoadingCount => _loading.Count;

        /// <summary>How far the floating origin has moved the world in total. World position = scene position + this.</summary>
        public Vector3 OriginOffset => _originOffset;

        /// <summary>Raised once, the first time every cell in range is loaded. Use it to start the game after the first load.</summary>
        public event System.Action InitialLoadCompleted;

        public void SetWorld(StreamingWorld world)
        {
            _world = world;
            _layout = null;
        }

        /// <summary>The cell layers that are loading, loaded or unloading now.</summary>
        public void GetCells(List<CellInfo> into)
        {
            into.Clear();
            foreach (var pair in _entries)
            {
                into.Add(new CellInfo(pair.Key, pair.Value.State, pair.Value.Path));
            }
        }

        /// <summary>Decides and loads at once, instead of waiting for the next interval.</summary>
        public void RefreshNow()
        {
            _timer = 0f;
            Tick();
        }

        /// <summary>Unloads every cell this streamer loaded.</summary>
        public void UnloadAll()
        {
            var keys = new List<CellLayerKey>(_loaded);
            for (var i = 0; i < keys.Count; i++)
            {
                BeginUnload(keys[i]);
            }
        }

        private void OnEnable()
        {
            Active = this;
        }

        private void OnDisable()
        {
            if (Active == this)
            {
                Active = null;
            }
        }

        private void Update()
        {
            _timer -= Time.unscaledDeltaTime;
            if (_timer > 0f)
            {
                return;
            }

            _timer = _updateInterval;
            Tick();
        }

        private void Tick()
        {
            if (!Streaming || _world == null || _focus == null || WorldStreaming.IsBlocked)
            {
                return;
            }

            if (_layout == null)
            {
                _layout = _world.ToLayout();
            }

            var position = _focus.position + _originOffset;
            UpdateDirection(position);

            var focus = new StreamingFocus(position.x, position.z, _direction.x, _direction.y, _world.LookAhead);
            var plan = StreamingPlanner.Build(_layout, focus, _loaded, _loading, _ignored, _world.MaxConcurrentLoads);

            for (var i = 0; i < plan.Unload.Count; i++)
            {
                BeginUnload(plan.Unload[i]);
            }

            for (var i = 0; i < plan.Load.Count; i++)
            {
                BeginLoad(plan.Load[i]);
            }

            if (!_initialReported && _loading.Count == 0 && plan.Load.Count == 0)
            {
                _initialReported = true;
                InitialLoadCompleted?.Invoke();
            }

            if (_floatingOrigin)
            {
                CheckOrigin();
            }
        }

        private void UpdateDirection(Vector3 position)
        {
            var now = Time.unscaledTime;
            if (_hasLastFocus)
            {
                var dt = now - _lastFocusTime;
                if (dt > 1e-4f)
                {
                    var velocity = new Vector2(position.x - _lastFocus.x, position.z - _lastFocus.z) / dt;
                    _direction = velocity.magnitude > 0.5f ? velocity.normalized : Vector2.zero;
                }
            }

            _lastFocus = position;
            _lastFocusTime = now;
            _hasLastFocus = true;
        }

        private void BeginLoad(CellLayerKey key)
        {
            var path = _world.SceneFor(key.Cell, key.Layer);
            if (string.IsNullOrEmpty(path) || SceneUtility.GetBuildIndexByScenePath(path) < 0)
            {
                Fail(key, "The scene '" + path + "' of cell " + key + " is not in the Build Settings.");
                return;
            }

            var operation = SceneManager.LoadSceneAsync(path, new LoadSceneParameters(LoadSceneMode.Additive));
            if (operation == null)
            {
                Fail(key, "Unity could not start loading '" + path + "'.");
                return;
            }

            _entries[key] = new Entry { State = CellState.Loading, Path = path };
            _loading.Add(key);
            operation.completed += _ => OnLoaded(key);
        }

        private void OnLoaded(CellLayerKey key)
        {
            if (this == null || !_entries.TryGetValue(key, out var entry))
            {
                return;
            }

            entry.Scene = SceneManager.GetSceneByPath(entry.Path);
            entry.State = CellState.Loaded;
            _loading.Remove(key);
            _loaded.Add(key);

            if (_originOffset != Vector3.zero && entry.Scene.IsValid())
            {
                ShiftRoots(entry.Scene, -_originOffset);
            }

            WorldStreaming.RaiseLoaded(key.Cell, key.Layer, entry.Scene);
        }

        private void BeginUnload(CellLayerKey key)
        {
            if (!_entries.TryGetValue(key, out var entry) || entry.State != CellState.Loaded)
            {
                return;
            }

            WorldStreaming.RaiseUnloading(key.Cell, key.Layer, entry.Scene);

            _loaded.Remove(key);
            var operation = entry.Scene.IsValid() ? SceneManager.UnloadSceneAsync(entry.Scene) : null;
            if (operation == null)
            {
                _entries.Remove(key);
                WorldStreaming.RaiseUnloaded(key.Cell, key.Layer, entry.Path);
                return;
            }

            entry.State = CellState.Unloading;
            _ignored.Add(key);
            operation.completed += _ => OnUnloaded(key);
        }

        private void OnUnloaded(CellLayerKey key)
        {
            _ignored.Remove(key);
            if (!_entries.TryGetValue(key, out var entry))
            {
                return;
            }

            _entries.Remove(key);
            WorldStreaming.RaiseUnloaded(key.Cell, key.Layer, entry.Path);
        }

        private void Fail(CellLayerKey key, string reason)
        {
            if (_failed.Add(key))
            {
                Debug.LogWarning("[Studio Streaming] " + reason + " The cell layer is skipped until the streamer is restarted.", this);
            }

            _ignored.Add(key);
        }

        // ---- Floating origin ----

        private void CheckOrigin()
        {
            var local = _focus.position;
            if (new Vector2(local.x, local.z).magnitude < _originThreshold)
            {
                return;
            }

            var size = Mathf.Max(1f, _world.CellSize);
            var offset = new Vector3(Mathf.Round(local.x / size) * size, 0f, Mathf.Round(local.z / size) * size);
            ShiftOrigin(offset);
        }

        /// <summary>Moves everything the streamer manages by minus <paramref name="offset"/> so the focus ends up near the origin.</summary>
        public void ShiftOrigin(Vector3 offset)
        {
            if (offset == Vector3.zero)
            {
                return;
            }

            var shifted = new HashSet<Transform>();
            foreach (var pair in _entries)
            {
                if (pair.Value.State == CellState.Loaded && pair.Value.Scene.IsValid())
                {
                    ShiftRoots(pair.Value.Scene, -offset);
                }
            }

            for (var i = 0; i < _shiftedWithOrigin.Count; i++)
            {
                var target = _shiftedWithOrigin[i];
                if (target != null && shifted.Add(target.root))
                {
                    target.root.position -= offset;
                }
            }

            if (_focus != null && !IsInCellScene(_focus.gameObject.scene) && shifted.Add(_focus.root))
            {
                _focus.root.position -= offset;
            }

            _originOffset += offset;
            _hasLastFocus = false;
            Physics.SyncTransforms();
            WorldStreaming.RaiseOriginShifted(offset);
        }

        private bool IsInCellScene(Scene scene)
        {
            foreach (var pair in _entries)
            {
                if (pair.Value.Scene.IsValid() && pair.Value.Scene == scene)
                {
                    return true;
                }
            }

            return false;
        }

        private static void ShiftRoots(Scene scene, Vector3 delta)
        {
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                roots[i].transform.position += delta;
            }
        }

        // ---- Gizmos ----

        private void OnDrawGizmos()
        {
            if (!_drawGizmos || _world == null)
            {
                return;
            }

            var layout = _layout ?? _world.ToLayout();
            var y = _focus != null ? _focus.position.y : 0f;
            var size = layout.CellSize;
            var count = 0;
            foreach (var pair in layout.Cells)
            {
                if (++count > 2500)
                {
                    break;
                }

                StreamingGrid.Center(pair.Key, size, layout.OriginX, layout.OriginZ, out var cx, out var cz);
                var center = new Vector3(cx, y, cz) - _originOffset;
                Gizmos.color = CellColor(pair.Key, pair.Value);
                Gizmos.DrawWireCube(center, new Vector3(size, 0.1f, size));
            }

            if (_focus != null)
            {
                for (var layer = 0; layer < layout.LayerCount; layer++)
                {
                    DrawCircle(_focus.position, layout.LoadRadius(layer), new Color(0.3f, 0.85f, 0.4f, 0.8f));
                    DrawCircle(_focus.position, layout.UnloadRadius(layer), new Color(0.9f, 0.6f, 0.2f, 0.5f));
                }
            }
        }

        private Color CellColor(CellCoord cell, List<int> layers)
        {
            var color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            for (var i = 0; i < layers.Count; i++)
            {
                if (!_entries.TryGetValue(new CellLayerKey(cell, layers[i]), out var entry))
                {
                    continue;
                }

                switch (entry.State)
                {
                    case CellState.Loaded:
                        return new Color(0.3f, 0.7f, 1f, 1f);
                    case CellState.Loading:
                        color = new Color(1f, 0.85f, 0.25f, 1f);
                        break;
                    default:
                        color = new Color(1f, 0.35f, 0.25f, 1f);
                        break;
                }
            }

            return color;
        }

        private static void DrawCircle(Vector3 center, float radius, Color color)
        {
            Gizmos.color = color;
            const int Segments = 48;
            var previous = center + new Vector3(radius, 0f, 0f);
            for (var i = 1; i <= Segments; i++)
            {
                var angle = i * Mathf.PI * 2f / Segments;
                var next = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
        }
    }
}
