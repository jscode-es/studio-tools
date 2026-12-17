using System;
using System.Collections.Generic;
using Studio.Runtime.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Studio.Runtime.Streaming.Save
{
    /// <summary>One cell layer that was unloaded: the state of every <see cref="Saveable"/> it held.</summary>
    [Serializable]
    public sealed class CellBlob
    {
        public int X;
        public int Z;
        public int Layer;
        public List<SaveEntity> Entities = new List<SaveEntity>();
    }

    /// <summary>The state of every unloaded cell, as it is written to a save file.</summary>
    [Serializable]
    public sealed class CellStoreData
    {
        public List<CellBlob> Cells = new List<CellBlob>();
    }

    /// <summary>
    /// Remembers what happened in a cell while it is unloaded. When a cell unloads, every <see cref="Saveable"/> in it is
    /// captured; when it loads again, they are restored, so a door that was opened stays open after the player walks away.
    /// The store is part of the save file through the Save System. Add it once, next to a <see cref="Saveable"/>.
    /// </summary>
    [RequireComponent(typeof(Saveable))]
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/World/Cell State Store")]
    public sealed class CellStateStore : SaveableState<CellStoreData>
    {
        private readonly Dictionary<CellLayerKey, CellBlob> _blobs = new Dictionary<CellLayerKey, CellBlob>();
        private readonly List<string> _problems = new List<string>();

        /// <summary>How many unloaded cells have a remembered state.</summary>
        public int RememberedCells => _blobs.Count;

        public override string StateKey => "CellStateStore";

        private void OnEnable()
        {
            WorldStreaming.CellUnloading += OnCellUnloading;
            WorldStreaming.CellLoaded += OnCellLoaded;
        }

        private void OnDisable()
        {
            WorldStreaming.CellUnloading -= OnCellUnloading;
            WorldStreaming.CellLoaded -= OnCellLoaded;
        }

        private void OnCellUnloading(CellCoord cell, int layer, Scene scene)
        {
            var blob = new CellBlob { X = cell.X, Z = cell.Z, Layer = layer };
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var saveables = roots[i].GetComponentsInChildren<Saveable>(true);
                for (var s = 0; s < saveables.Length; s++)
                {
                    if (string.IsNullOrEmpty(saveables[s].Id))
                    {
                        continue;
                    }

                    var entity = saveables[s].Capture(_problems);
                    if (entity != null)
                    {
                        blob.Entities.Add(entity);
                    }
                }
            }

            ReportProblems();
            var key = new CellLayerKey(cell, layer);
            if (blob.Entities.Count == 0)
            {
                _blobs.Remove(key);
            }
            else
            {
                _blobs[key] = blob;
            }
        }

        private void OnCellLoaded(CellCoord cell, int layer, Scene scene)
        {
            var key = new CellLayerKey(cell, layer);
            if (!_blobs.TryGetValue(key, out var blob))
            {
                return;
            }

            var byId = new Dictionary<string, SaveEntity>();
            for (var i = 0; i < blob.Entities.Count; i++)
            {
                if (blob.Entities[i] != null && !string.IsNullOrEmpty(blob.Entities[i].Id))
                {
                    byId[blob.Entities[i].Id] = blob.Entities[i];
                }
            }

            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var saveables = roots[i].GetComponentsInChildren<Saveable>(true);
                for (var s = 0; s < saveables.Length; s++)
                {
                    if (byId.TryGetValue(saveables[s].Id, out var entity))
                    {
                        saveables[s].Restore(entity, _problems);
                    }
                }
            }

            ReportProblems();

            // The cell is live again: its state belongs to the scene, and the Save System captures it from there.
            _blobs.Remove(key);
        }

        protected override CellStoreData Capture()
        {
            var data = new CellStoreData();
            foreach (var pair in _blobs)
            {
                data.Cells.Add(pair.Value);
            }

            data.Cells.Sort((a, b) =>
            {
                var byX = a.X.CompareTo(b.X);
                if (byX != 0)
                {
                    return byX;
                }

                var byZ = a.Z.CompareTo(b.Z);
                return byZ != 0 ? byZ : a.Layer.CompareTo(b.Layer);
            });
            return data;
        }

        protected override void Restore(CellStoreData state)
        {
            _blobs.Clear();
            if (state.Cells == null)
            {
                return;
            }

            for (var i = 0; i < state.Cells.Count; i++)
            {
                var blob = state.Cells[i];
                if (blob != null)
                {
                    _blobs[new CellLayerKey(new CellCoord(blob.X, blob.Z), blob.Layer)] = blob;
                }
            }
        }

        private void ReportProblems()
        {
            for (var i = 0; i < _problems.Count; i++)
            {
                Debug.LogWarning("[Studio Streaming] " + _problems[i], this);
            }

            _problems.Clear();
        }
    }
}
