using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Streaming
{
    /// <summary>A layer of detail: its own distances, so terrain and big buildings can be seen from far away and props only close up.</summary>
    [Serializable]
    public sealed class StreamingLayer
    {
        [Tooltip("The layer's name, used in the cell scene file names and in the editor.")]
        public string Name = "Base";

        [Tooltip("A cell loads this layer when it is closer than this, in metres (measured to the cell's edge).")]
        [Min(1f)]
        public float LoadRadius = 300f;

        [Tooltip("A loaded cell unloads this layer when it is farther than this. Keep it above the load radius so cells do not flicker on the border.")]
        [Min(1f)]
        public float UnloadRadius = 400f;
    }

    /// <summary>The scene that holds one layer of one cell.</summary>
    [Serializable]
    public sealed class CellLayerScene
    {
        public int Layer;

        [Tooltip("Asset path of the scene, as listed in the Build Settings.")]
        public string Scene = string.Empty;
    }

    /// <summary>One cell of the grid and the scenes of its layers.</summary>
    [Serializable]
    public sealed class CellEntry
    {
        public int X;

        public int Z;

        public List<CellLayerScene> Scenes = new List<CellLayerScene>();
    }

    /// <summary>
    /// A streamed world: the grid, the layers with their distances and the scene of every cell layer. The editor creates and
    /// fills it when it splits a scene into cells; the <see cref="WorldStreamer"/> reads it while the game runs.
    /// </summary>
    [CreateAssetMenu(fileName = "StreamingWorld", menuName = "Studio/Streaming World")]
    public sealed class StreamingWorld : ScriptableObject
    {
        [Tooltip("Side of a square cell, in metres.")]
        [Min(1f)]
        [SerializeField]
        private float _cellSize = 100f;

        [Tooltip("The world position (X and Z) of the corner of cell (0, 0). Cells grow towards +X and +Z, and towards negative numbers on the other side.")]
        [SerializeField]
        private Vector2 _origin = Vector2.zero;

        [SerializeField]
        private List<StreamingLayer> _layers = new List<StreamingLayer> { new StreamingLayer() };

        [SerializeField]
        private List<CellEntry> _cells = new List<CellEntry>();

        [Tooltip("How many cell scenes may be loading at once. Lower values mean fewer hitches and slower catching up.")]
        [Min(1)]
        [SerializeField]
        private int _maxConcurrentLoads = 2;

        [Tooltip("Metres of distance a cell straight ahead is worth, so cells in the direction of travel load first. 0 loads strictly nearest first.")]
        [Min(0f)]
        [SerializeField]
        private float _lookAhead = 50f;

        public float CellSize => _cellSize;

        public Vector2 Origin => _origin;

        public IReadOnlyList<StreamingLayer> Layers => _layers;

        public IReadOnlyList<CellEntry> Cells => _cells;

        public int MaxConcurrentLoads => _maxConcurrentLoads;

        public float LookAhead => _lookAhead;

        /// <summary>The index of the layer with that name, or -1.</summary>
        public int LayerIndex(string layerName)
        {
            for (var i = 0; i < _layers.Count; i++)
            {
                if (string.Equals(_layers[i].Name, layerName, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>The scene path of a cell layer, or an empty string when the cell has none.</summary>
        public string SceneFor(CellCoord cell, int layer)
        {
            for (var i = 0; i < _cells.Count; i++)
            {
                var entry = _cells[i];
                if (entry.X != cell.X || entry.Z != cell.Z)
                {
                    continue;
                }

                for (var s = 0; s < entry.Scenes.Count; s++)
                {
                    if (entry.Scenes[s].Layer == layer)
                    {
                        return entry.Scenes[s].Scene ?? string.Empty;
                    }
                }
            }

            return string.Empty;
        }

        /// <summary>The world as plain data for the planner.</summary>
        public WorldLayout ToLayout()
        {
            var load = new List<float>();
            var unload = new List<float>();
            for (var i = 0; i < _layers.Count; i++)
            {
                load.Add(_layers[i].LoadRadius);
                unload.Add(_layers[i].UnloadRadius);
            }

            var layout = new WorldLayout(Mathf.Max(1f, _cellSize), _origin.x, _origin.y, load, unload);
            for (var i = 0; i < _cells.Count; i++)
            {
                var entry = _cells[i];
                for (var s = 0; s < entry.Scenes.Count; s++)
                {
                    var scene = entry.Scenes[s];
                    if (scene.Layer >= 0 && scene.Layer < _layers.Count && !string.IsNullOrEmpty(scene.Scene))
                    {
                        layout.AddCell(new CellCoord(entry.X, entry.Z), scene.Layer);
                    }
                }
            }

            return layout;
        }

        /// <summary>Sets the grid, the layers and the cells. Used by the editor tools.</summary>
        public void Configure(float cellSize, Vector2 origin, IEnumerable<StreamingLayer> layers, IEnumerable<CellEntry> cells)
        {
            _cellSize = Mathf.Max(1f, cellSize);
            _origin = origin;
            _layers = layers == null ? new List<StreamingLayer>() : new List<StreamingLayer>(layers);
            _cells = cells == null ? new List<CellEntry>() : new List<CellEntry>(cells);
        }
    }
}
