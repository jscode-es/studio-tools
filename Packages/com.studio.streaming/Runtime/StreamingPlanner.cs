using System;
using System.Collections.Generic;

namespace Studio.Runtime.Streaming
{
    /// <summary>Where the focus (usually the player) is and where it is heading.</summary>
    public readonly struct StreamingFocus
    {
        public StreamingFocus(float x, float z, float directionX, float directionZ, float lookAhead)
        {
            X = x;
            Z = z;
            DirectionX = directionX;
            DirectionZ = directionZ;
            LookAhead = lookAhead;
        }

        public float X { get; }

        public float Z { get; }

        /// <summary>Unit vector of the direction of travel, or (0, 0) when the focus is standing still.</summary>
        public float DirectionX { get; }

        public float DirectionZ { get; }

        /// <summary>How many metres of distance a cell straight ahead is worth: cells in the direction of travel load first.</summary>
        public float LookAhead { get; }
    }

    /// <summary>What to load and unload now.</summary>
    public sealed class StreamingPlan
    {
        public List<CellLayerKey> Load { get; } = new List<CellLayerKey>();

        public List<CellLayerKey> Unload { get; } = new List<CellLayerKey>();
    }

    /// <summary>
    /// Decides which cell layers to load and unload. A layer loads when its cell is within the layer's load radius and unloads
    /// beyond its (larger) unload radius, so a player standing on a border does not make cells come and go. Loads are ordered
    /// by distance, with a bonus for cells ahead, and limited so that only a few run at once.
    /// </summary>
    public static class StreamingPlanner
    {
        /// <param name="layout">The world.</param>
        /// <param name="focus">The focus position and direction of travel (world coordinates).</param>
        /// <param name="loaded">Layers that are loaded now.</param>
        /// <param name="loading">Layers being loaded now; they count against the limit and are never unloaded.</param>
        /// <param name="ignored">Layers to leave alone: being unloaded, or that failed to load.</param>
        /// <param name="maxConcurrentLoads">How many loads may run at once, counting the ones in <paramref name="loading"/>.</param>
        public static StreamingPlan Build(
            WorldLayout layout,
            StreamingFocus focus,
            IReadOnlyCollection<CellLayerKey> loaded,
            IReadOnlyCollection<CellLayerKey> loading,
            IReadOnlyCollection<CellLayerKey> ignored,
            int maxConcurrentLoads)
        {
            var plan = new StreamingPlan();
            var loadedSet = new HashSet<CellLayerKey>(loaded);
            var loadingSet = new HashSet<CellLayerKey>(loading);
            var ignoredSet = new HashSet<CellLayerKey>(ignored);

            var candidates = new List<Candidate>();
            var unloads = new List<Candidate>();

            foreach (var pair in layout.Cells)
            {
                var cell = pair.Key;
                var distance = StreamingGrid.DistanceToCell(focus.X, focus.Z, cell, layout.CellSize, layout.OriginX, layout.OriginZ);
                StreamingGrid.Center(cell, layout.CellSize, layout.OriginX, layout.OriginZ, out var cx, out var cz);
                var score = distance - focus.LookAhead * Ahead(focus, cx, cz);

                for (var i = 0; i < pair.Value.Count; i++)
                {
                    var layer = pair.Value[i];
                    var key = new CellLayerKey(cell, layer);
                    if (ignoredSet.Contains(key) || loadingSet.Contains(key))
                    {
                        continue;
                    }

                    if (loadedSet.Contains(key))
                    {
                        if (distance > layout.UnloadRadius(layer))
                        {
                            unloads.Add(new Candidate(key, distance));
                        }
                    }
                    else if (distance <= layout.LoadRadius(layer))
                    {
                        candidates.Add(new Candidate(key, score));
                    }
                }
            }

            candidates.Sort(CompareLoads);
            var slots = Math.Max(0, maxConcurrentLoads - loadingSet.Count);
            for (var i = 0; i < candidates.Count && i < slots; i++)
            {
                plan.Load.Add(candidates[i].Key);
            }

            unloads.Sort((a, b) => b.Score.CompareTo(a.Score));
            for (var i = 0; i < unloads.Count; i++)
            {
                plan.Unload.Add(unloads[i].Key);
            }

            return plan;
        }

        /// <summary>1 for a cell straight ahead, 0 for one to the side or behind, in between otherwise.</summary>
        private static float Ahead(StreamingFocus focus, float cx, float cz)
        {
            if (focus.DirectionX == 0f && focus.DirectionZ == 0f)
            {
                return 0f;
            }

            var dx = cx - focus.X;
            var dz = cz - focus.Z;
            var length = (float)Math.Sqrt(dx * dx + dz * dz);
            if (length < 1e-4f)
            {
                return 0f;
            }

            var dot = (dx * focus.DirectionX + dz * focus.DirectionZ) / length;
            return dot > 0f ? dot : 0f;
        }

        private static int CompareLoads(Candidate a, Candidate b)
        {
            var byScore = a.Score.CompareTo(b.Score);
            if (byScore != 0)
            {
                return byScore;
            }

            var byLayer = a.Key.Layer.CompareTo(b.Key.Layer);
            if (byLayer != 0)
            {
                return byLayer;
            }

            var byX = a.Key.Cell.X.CompareTo(b.Key.Cell.X);
            return byX != 0 ? byX : a.Key.Cell.Z.CompareTo(b.Key.Cell.Z);
        }

        private readonly struct Candidate
        {
            public Candidate(CellLayerKey key, float score)
            {
                Key = key;
                Score = score;
            }

            public CellLayerKey Key { get; }

            public float Score { get; }
        }
    }
}
