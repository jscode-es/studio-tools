using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Studio.Runtime.Streaming
{
    /// <summary>
    /// The events of the streamed world and the gate other modules use to pause it. Listen here instead of referencing a
    /// <see cref="WorldStreamer"/>: it is the same whichever streamer is in the scene.
    /// </summary>
    public static class WorldStreaming
    {
        private static readonly List<Func<bool>> s_blockers = new List<Func<bool>>();

        /// <summary>A cell layer's scene was loaded and is active.</summary>
        public static event Action<CellCoord, int, Scene> CellLoaded;

        /// <summary>A cell layer is about to be unloaded. Its scene is still loaded, so objects can save their state now.</summary>
        public static event Action<CellCoord, int, Scene> CellUnloading;

        /// <summary>A cell layer's scene was unloaded. The last argument is its scene path.</summary>
        public static event Action<CellCoord, int, string> CellUnloaded;

        /// <summary>The floating origin moved the world by this offset (the objects moved by minus the offset).</summary>
        public static event Action<Vector3> OriginShifted;

        /// <summary>True while any blocker says so. The streamer plans nothing while it is blocked.</summary>
        public static bool IsBlocked
        {
            get
            {
                for (var i = 0; i < s_blockers.Count; i++)
                {
                    if (s_blockers[i]())
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Registers a function that returns true while streaming should wait (for example while a scene group loads).</summary>
        public static void AddBlocker(Func<bool> blocker)
        {
            if (blocker != null && !s_blockers.Contains(blocker))
            {
                s_blockers.Add(blocker);
            }
        }

        public static void RemoveBlocker(Func<bool> blocker)
        {
            s_blockers.Remove(blocker);
        }

        internal static void RaiseLoaded(CellCoord cell, int layer, Scene scene) => CellLoaded?.Invoke(cell, layer, scene);

        internal static void RaiseUnloading(CellCoord cell, int layer, Scene scene) => CellUnloading?.Invoke(cell, layer, scene);

        internal static void RaiseUnloaded(CellCoord cell, int layer, string path) => CellUnloaded?.Invoke(cell, layer, path);

        internal static void RaiseOriginShifted(Vector3 offset) => OriginShifted?.Invoke(offset);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_blockers.Clear();
            CellLoaded = null;
            CellUnloading = null;
            CellUnloaded = null;
            OriginShifted = null;
        }
    }
}
