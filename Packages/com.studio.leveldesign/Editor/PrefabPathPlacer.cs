using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    public readonly struct PathPlaceResult
    {
        public PathPlaceResult(bool success, int placed, string message)
        {
            Success = success;
            Placed = placed;
            Message = message;
        }

        public bool Success { get; }

        public int Placed { get; }

        public string Message { get; }
    }

    /// <summary>Places the prefabs of a palette along a path: one Undo step, in the palette's container.</summary>
    public static class PrefabPathPlacer
    {
        private const string UndoName = "Place prefabs along a path";
        private const float SurfaceReach = 5f;

        public static PathPlaceResult Place(PrefabPalette palette, GameObject source)
        {
            if (palette == null)
            {
                return new PathPlaceResult(false, 0, "Choose or create a palette first.");
            }

            var items = PrefabPainterState.ItemsInUse();
            if (items.Count == 0)
            {
                return new PathPlaceResult(false, 0, "The palette has no prefabs in use. Add or enable some first.");
            }

            if (!PrefabPathSource.TryRead(source, palette.PathClosed, out var points, out var closed, out var description))
            {
                return new PathPlaceResult(false, 0, PrefabPathSource.HasExtraReaders
                    ? "The selected object is not a path. Select an object with a spline, or an object with at least two child objects."
                    : "The selected object is not a path. Select an object with at least two child objects, or use Create a path.");
            }

            var samples = PathSampler.Sample(points, closed, palette.PathSpacing);
            if (samples.Count == 0)
            {
                return new PathPlaceResult(false, 0, "The path has no length. Move its points apart.");
            }

            var container = PrefabContainers.GetOrCreate(palette.ContainerPath);
            var weights = new List<float>(items.Count);
            foreach (var item in items)
            {
                weights.Add(item.Weight);
            }

            var random = new System.Random(Environment.TickCount);
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);
            var group = Undo.GetCurrentGroup();

            var placed = 0;
            var skipped = 0;
            var mask = palette.Mask;
            foreach (var sample in samples)
            {
                var index = PrefabPlacementMath.PickWeighted(weights, random);
                if (index < 0)
                {
                    continue;
                }

                var position = PathPlacementMath.Offset(sample, Vector3.up, palette.PathSideOffset, palette.PathJitter, random);
                var normal = Vector3.up;
                if (palette.PathSnapToSurface)
                {
                    var from = position + Vector3.up * SurfaceReach;
                    if (PrefabSurface.TryHit(new Ray(from, Vector3.down), container, out var hitPoint, out var hitNormal))
                    {
                        position = hitPoint;
                        normal = hitNormal;
                    }
                }

                if (!mask.Allows(position, normal))
                {
                    skipped++;
                    continue;
                }

                Quaternion rotation;
                if (palette.PathAlign)
                {
                    rotation = PathPlacementMath.Facing(sample.Tangent, normal, palette.PathYaw);
                }
                else
                {
                    rotation = PrefabPlacementMath.Rotation(normal, palette.AlignToNormal, palette.RandomYaw, palette.MaxTilt, random);
                }

                var scale = PrefabPlacementMath.Scale(palette.ScaleMin, palette.ScaleMax, random);
                PrefabPainterTool.Spawn(items[index].Prefab, container, position + normal * palette.VerticalOffset, rotation, scale);
                placed++;
            }

            Undo.CollapseUndoOperations(group);
            var message = "Placed " + placed + " prefabs along " + description + (closed ? ", closed" : string.Empty) + ".";
            if (skipped > 0)
            {
                message += " " + skipped + " were left out by the slope and height limits.";
            }

            return new PathPlaceResult(placed > 0, placed, message);
        }
    }

    /// <summary>Creates a path made of child objects, which works in every project.</summary>
    public static class PrefabPathFactory
    {
        private const int PointCount = 3;
        private const float PointSpacing = 5f;

        [MenuItem("GameObject/Studio/Level Design/Create Path", false, 40)]
        public static void CreateFromMenu()
        {
            Create();
        }

        public static GameObject Create()
        {
            var view = SceneView.lastActiveSceneView;
            var origin = view != null ? view.pivot : Vector3.zero;

            var path = new GameObject("Path");
            Undo.RegisterCreatedObjectUndo(path, "Create path");
            path.transform.position = origin;

            for (var i = 0; i < PointCount; i++)
            {
                var point = new GameObject("Point " + (i + 1));
                Undo.RegisterCreatedObjectUndo(point, "Create path");
                point.transform.SetParent(path.transform, false);
                point.transform.localPosition = new Vector3(i * PointSpacing, 0f, 0f);
            }

            Selection.activeGameObject = path;
            return path;
        }
    }

    /// <summary>Draws the selected path and the spots where prefabs would go, while the Prefab Painter window is open.</summary>
    [InitializeOnLoad]
    public static class PrefabPathGizmos
    {
        private const int MaxDrawn = 400;

        static PrefabPathGizmos()
        {
            SceneView.duringSceneGui -= OnSceneGui;
            SceneView.duringSceneGui += OnSceneGui;
        }

        /// <summary>The window turns the preview on while it is open.</summary>
        public static bool Enabled { get; set; }

        private static void OnSceneGui(SceneView sceneView)
        {
            if (!Enabled || Event.current.type != EventType.Repaint)
            {
                return;
            }

            var palette = PrefabPainterState.Palette;
            var selected = Selection.activeGameObject;
            if (palette == null || selected == null)
            {
                return;
            }

            if (!PrefabPathSource.TryRead(selected, palette.PathClosed, out var points, out var closed, out _))
            {
                return;
            }

            Handles.color = new Color(0.35f, 0.7f, 1f, 1f);
            var line = new List<Vector3>(points);
            if (closed)
            {
                line.Add(points[0]);
            }

            Handles.DrawAAPolyLine(3f, line.ToArray());

            var samples = PathSampler.Sample(points, closed, palette.PathSpacing);
            var step = Mathf.Max(1, samples.Count / MaxDrawn);
            for (var i = 0; i < samples.Count; i += step)
            {
                var position = PathPlacementMath.Offset(samples[i], Vector3.up, palette.PathSideOffset, 0f, null);
                Handles.DrawWireDisc(position, Vector3.up, 0.2f);
            }
        }
    }
}
