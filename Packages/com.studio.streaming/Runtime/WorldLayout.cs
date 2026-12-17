using System;
using System.Collections.Generic;

namespace Studio.Runtime.Streaming
{
    /// <summary>
    /// The shape of a streamed world as plain data: the grid, the radii of each layer and which layers each cell has. The
    /// <see cref="StreamingWorld"/> asset produces one, and the planner works on it, so the streaming rules can be tested
    /// without assets or scenes.
    /// </summary>
    public sealed class WorldLayout
    {
        private readonly float[] _loadRadii;
        private readonly float[] _unloadRadii;
        private readonly Dictionary<CellCoord, List<int>> _cells = new Dictionary<CellCoord, List<int>>();

        public WorldLayout(float cellSize, float originX, float originZ, IReadOnlyList<float> loadRadii, IReadOnlyList<float> unloadRadii)
        {
            if (cellSize <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cellSize), cellSize, "A cell needs a size above 0.");
            }

            if (loadRadii == null || unloadRadii == null || loadRadii.Count != unloadRadii.Count)
            {
                throw new ArgumentException("Every layer needs a load radius and an unload radius.");
            }

            CellSize = cellSize;
            OriginX = originX;
            OriginZ = originZ;
            _loadRadii = new float[loadRadii.Count];
            _unloadRadii = new float[loadRadii.Count];
            for (var i = 0; i < loadRadii.Count; i++)
            {
                _loadRadii[i] = loadRadii[i];
                _unloadRadii[i] = Math.Max(unloadRadii[i], loadRadii[i]);
            }
        }

        public float CellSize { get; }

        public float OriginX { get; }

        public float OriginZ { get; }

        public int LayerCount => _loadRadii.Length;

        public IEnumerable<KeyValuePair<CellCoord, List<int>>> Cells => _cells;

        public int CellCount => _cells.Count;

        public float LoadRadius(int layer) => _loadRadii[layer];

        /// <summary>The distance beyond which a loaded layer is unloaded. It is never below the load radius.</summary>
        public float UnloadRadius(int layer) => _unloadRadii[layer];

        public void AddCell(CellCoord cell, int layer)
        {
            if (layer < 0 || layer >= LayerCount)
            {
                throw new ArgumentOutOfRangeException(nameof(layer), layer, "There is no such layer.");
            }

            if (!_cells.TryGetValue(cell, out var layers))
            {
                layers = new List<int>();
                _cells[cell] = layers;
            }

            if (!layers.Contains(layer))
            {
                layers.Add(layer);
                layers.Sort();
            }
        }

        public bool Has(CellLayerKey key)
        {
            return _cells.TryGetValue(key.Cell, out var layers) && layers.Contains(key.Layer);
        }
    }
}
