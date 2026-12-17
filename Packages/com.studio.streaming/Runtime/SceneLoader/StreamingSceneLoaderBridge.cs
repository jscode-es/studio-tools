using System.Collections.Generic;
using Studio.Runtime.SceneLoading;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Studio.Runtime.Streaming.SceneLoader
{
    /// <summary>
    /// Connects World Streaming with the Scene Loader: streaming pauses while a scene group is loading, and the cells
    /// that are loaded are kept alive when the Scene Loader replaces the previous group.
    /// Add it once, next to the <see cref="WorldStreamer"/>. It is only compiled when the Scene Loader package is installed.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/World/Streaming Scene Loader Bridge")]
    public sealed class StreamingSceneLoaderBridge : MonoBehaviour
    {
        private readonly HashSet<string> _kept = new HashSet<string>();
        private readonly List<WorldStreamer.CellInfo> _cells = new List<WorldStreamer.CellInfo>();

        private static bool IsSceneLoading() => StudioScenes.IsLoading;

        private void OnEnable()
        {
            WorldStreaming.AddBlocker(IsSceneLoading);
            WorldStreaming.CellLoaded += OnCellLoaded;
            WorldStreaming.CellUnloaded += OnCellUnloaded;

            // Cells that were loaded before this component woke up.
            var streamer = WorldStreamer.Active;
            if (streamer == null)
            {
                return;
            }

            streamer.GetCells(_cells);
            for (var i = 0; i < _cells.Count; i++)
            {
                if (_cells[i].State == WorldStreamer.CellState.Loaded)
                {
                    Keep(_cells[i].ScenePath);
                }
            }
        }

        private void OnDisable()
        {
            WorldStreaming.RemoveBlocker(IsSceneLoading);
            WorldStreaming.CellLoaded -= OnCellLoaded;
            WorldStreaming.CellUnloaded -= OnCellUnloaded;

            foreach (var path in _kept)
            {
                StudioScenes.ReleaseKept(path);
            }

            _kept.Clear();
        }

        private void OnCellLoaded(CellCoord cell, int layer, Scene scene)
        {
            Keep(scene.path);
        }

        private void OnCellUnloaded(CellCoord cell, int layer, string path)
        {
            if (!string.IsNullOrEmpty(path) && _kept.Remove(path))
            {
                StudioScenes.ReleaseKept(path);
            }
        }

        private void Keep(string path)
        {
            if (!string.IsNullOrEmpty(path) && _kept.Add(path))
            {
                StudioScenes.KeepLoaded(path);
            }
        }
    }
}
