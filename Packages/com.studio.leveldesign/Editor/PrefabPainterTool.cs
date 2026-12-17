using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>
    /// The painting itself, in the scene view. Brush mode scatters prefabs inside a disc that follows the mouse
    /// (Shift erases, Ctrl and the mouse wheel change the size); Place mode puts down one prefab at a time.
    /// A whole stroke is a single Undo step.
    /// </summary>
    [InitializeOnLoad]
    public static class PrefabPainterTool
    {
        private const string UndoName = "Paint prefabs";

        private static bool s_stroking;
        private static int s_undoGroup;
        private static Vector3 s_lastStamp;
        private static System.Random s_strokeRandom;
        private static int s_placeSeed = Environment.TickCount;
        private static float s_extraYaw;

        static PrefabPainterTool()
        {
            SceneView.duringSceneGui -= OnSceneGui;
            SceneView.duringSceneGui += OnSceneGui;
        }

        private static void OnSceneGui(SceneView sceneView)
        {
            var mode = PrefabPainterState.Mode;
            var palette = PrefabPainterState.Palette;
            if (mode == PrefabPainterMode.Off || palette == null)
            {
                return;
            }

            var current = Event.current;
            var controlId = GUIUtility.GetControlID(FocusType.Passive);
            if (current.type == EventType.Layout)
            {
                // Without this a click would select the object under the mouse.
                HandleUtility.AddDefaultControl(controlId);
                return;
            }

            sceneView.wantsMouseMove = true;
            var container = PrefabContainers.Find(palette.ContainerPath);
            var hasHit = PrefabSurface.TryHit(HandleUtility.GUIPointToWorldRay(current.mousePosition), container, out var point, out var normal);

            if (current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
            {
                PrefabPainterState.SetMode(PrefabPainterMode.Off);
                current.Use();
                return;
            }

            if (mode == PrefabPainterMode.Brush)
            {
                HandleBrush(current, controlId, palette, hasHit, point, normal);
            }
            else
            {
                HandlePlace(current, controlId, palette, hasHit, point, normal, sceneView);
            }

            if (current.type == EventType.Repaint)
            {
                DrawHud(mode, palette, hasHit, point, normal, current.shift);
            }
            else if (current.type == EventType.MouseMove || current.type == EventType.MouseDrag)
            {
                sceneView.Repaint();
            }
        }

        // ---- Brush ----

        private static void HandleBrush(Event current, int controlId, PrefabPalette palette, bool hasHit, Vector3 point, Vector3 normal)
        {
            if (current.type == EventType.ScrollWheel && (current.control || current.command))
            {
                var factor = current.delta.y > 0f ? 1.1f : 1f / 1.1f;
                palette.SetRadius(palette.Radius * factor);
                EditorUtility.SetDirty(palette);
                PrefabPainterState.NotifyChanged();
                current.Use();
                return;
            }

            if (current.alt)
            {
                return;
            }

            switch (current.type)
            {
                case EventType.MouseDown when current.button == 0:
                    GUIUtility.hotControl = controlId;
                    BeginStroke();
                    if (hasHit)
                    {
                        Stamp(palette, point, normal, current.shift);
                    }

                    current.Use();
                    break;

                case EventType.MouseDrag when current.button == 0 && GUIUtility.hotControl == controlId:
                    if (hasHit && Vector3.Distance(point, s_lastStamp) >= Mathf.Max(palette.Radius * 0.35f, 0.1f))
                    {
                        Stamp(palette, point, normal, current.shift);
                    }

                    current.Use();
                    break;

                case EventType.MouseUp when current.button == 0 && GUIUtility.hotControl == controlId:
                    GUIUtility.hotControl = 0;
                    EndStroke();
                    current.Use();
                    break;
            }
        }

        private static void BeginStroke()
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);
            s_undoGroup = Undo.GetCurrentGroup();
            s_strokeRandom = new System.Random(Environment.TickCount);
            s_stroking = true;
            s_lastStamp = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        }

        private static void EndStroke()
        {
            if (s_stroking)
            {
                Undo.CollapseUndoOperations(s_undoGroup);
            }

            s_stroking = false;
        }

        private static void Stamp(PrefabPalette palette, Vector3 centre, Vector3 normal, bool erase)
        {
            s_lastStamp = centre;
            if (erase)
            {
                Erase(palette, centre);
            }
            else
            {
                Paint(palette, centre, normal);
            }
        }

        private static void Paint(PrefabPalette palette, Vector3 centre, Vector3 normal)
        {
            var items = PrefabPainterState.ItemsInUse();
            if (items.Count == 0)
            {
                return;
            }

            var container = PrefabContainers.GetOrCreate(palette.ContainerPath);
            PrefabScatter.Tangents(normal, out var first, out var second);
            var existing = PrefabSurface.NearbyOffsets(container, centre, first, second, palette.Radius);
            var points = PrefabScatter.Disc(
                palette.Radius, PrefabScatter.CountFor(palette.Radius, palette.Density), palette.MinDistance, existing, s_strokeRandom);

            var weights = new List<float>(items.Count);
            foreach (var item in items)
            {
                weights.Add(item.Weight);
            }

            var reach = Mathf.Max(palette.Radius, 1f);
            var mask = palette.Mask;
            foreach (var offset in points)
            {
                var from = centre + first * offset.x + second * offset.y + normal * reach;
                if (!PrefabSurface.TryHit(new Ray(from, -normal), container, out var hitPoint, out var hitNormal))
                {
                    continue;
                }

                if (!mask.Allows(hitPoint, hitNormal))
                {
                    continue;
                }

                var index = PrefabPlacementMath.PickWeighted(weights, s_strokeRandom);
                if (index < 0)
                {
                    continue;
                }

                var rotation = PrefabPlacementMath.Rotation(hitNormal, palette.AlignToNormal, palette.RandomYaw, palette.MaxTilt, s_strokeRandom);
                var scale = PrefabPlacementMath.Scale(palette.ScaleMin, palette.ScaleMax, s_strokeRandom);
                Spawn(items[index].Prefab, container, hitPoint + hitNormal * palette.VerticalOffset, rotation, scale);
            }
        }

        private static void Erase(PrefabPalette palette, Vector3 centre)
        {
            var container = PrefabContainers.Find(palette.ContainerPath);
            if (container == null)
            {
                return;
            }

            var doomed = new List<GameObject>();
            foreach (Transform child in container)
            {
                if ((child.position - centre).sqrMagnitude <= palette.Radius * palette.Radius)
                {
                    doomed.Add(child.gameObject);
                }
            }

            foreach (var gameObject in doomed)
            {
                Undo.DestroyObjectImmediate(gameObject);
            }
        }

        // ---- Place ----

        private static void HandlePlace(Event current, int controlId, PrefabPalette palette, bool hasHit, Vector3 point, Vector3 normal, SceneView sceneView)
        {
            if (current.alt)
            {
                return;
            }

            if (current.type == EventType.KeyDown && current.keyCode == KeyCode.R)
            {
                s_extraYaw += 90f;
                current.Use();
                sceneView.Repaint();
                return;
            }

            if (current.type == EventType.MouseDown && current.button == 0 && hasHit)
            {
                GUIUtility.hotControl = controlId;
                var items = PrefabPainterState.ItemsInUse();
                if (items.Count > 0)
                {
                    Undo.IncrementCurrentGroup();
                    Undo.SetCurrentGroupName(UndoName);
                    var group = Undo.GetCurrentGroup();
                    var plan = Plan(palette, items, ResolvePlacePoint(current, palette, point, normal), normal);
                    var container = PrefabContainers.GetOrCreate(palette.ContainerPath);
                    Spawn(plan.Prefab, container, plan.Position, plan.Rotation, plan.Scale);
                    Undo.CollapseUndoOperations(group);
                    s_placeSeed = Environment.TickCount ^ s_placeSeed * 31;
                }

                current.Use();
            }
            else if (current.type == EventType.MouseUp && current.button == 0 && GUIUtility.hotControl == controlId)
            {
                GUIUtility.hotControl = 0;
                current.Use();
            }
        }

        private readonly struct PlacePlan
        {
            public PlacePlan(GameObject prefab, Vector3 position, Quaternion rotation, float scale)
            {
                Prefab = prefab;
                Position = position;
                Rotation = rotation;
                Scale = scale;
            }

            public GameObject Prefab { get; }

            public Vector3 Position { get; }

            public Quaternion Rotation { get; }

            public float Scale { get; }
        }

        // The same seed drives the ghost and the real placement, so what you see is what you get.
        private static PlacePlan Plan(PrefabPalette palette, List<PrefabPalette.Item> items, Vector3 position, Vector3 normal)
        {
            var random = new System.Random(s_placeSeed);
            var weights = new List<float>(items.Count);
            foreach (var item in items)
            {
                weights.Add(item.Weight);
            }

            var index = Mathf.Max(PrefabPlacementMath.PickWeighted(weights, random), 0);
            var rotation = PrefabPlacementMath.Rotation(normal, palette.AlignToNormal, palette.RandomYaw, palette.MaxTilt, random);
            rotation = Quaternion.AngleAxis(s_extraYaw, Vector3.up) * rotation;
            var scale = PrefabPlacementMath.Scale(palette.ScaleMin, palette.ScaleMax, random);
            return new PlacePlan(items[index].Prefab, position + normal * palette.VerticalOffset, rotation, scale);
        }

        private static Vector3 ResolvePlacePoint(Event current, PrefabPalette palette, Vector3 point, Vector3 normal)
        {
            var grid = palette.SnapToGrid ? BlockoutSettings.instance.GridSize : 0f;
            return BlockoutDropPlacement.Resolve(HandleUtility.GUIPointToWorldRay(current.mousePosition), grid, true, point, normal);
        }

        // ---- Shared ----

        internal static void Spawn(GameObject prefab, Transform parent, Vector3 position, Quaternion rotation, float scale)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(instance, UndoName);
            instance.transform.SetPositionAndRotation(position, rotation * prefab.transform.rotation);
            instance.transform.localScale = prefab.transform.localScale * scale;
        }

        private static void DrawHud(PrefabPainterMode mode, PrefabPalette palette, bool hasHit, Vector3 point, Vector3 normal, bool erasing)
        {
            if (hasHit)
            {
                if (mode == PrefabPainterMode.Brush)
                {
                    var colour = erasing ? new Color(1f, 0.3f, 0.25f, 1f) : new Color(0.35f, 0.7f, 1f, 1f);
                    Handles.color = new Color(colour.r, colour.g, colour.b, 0.12f);
                    Handles.DrawSolidDisc(point, normal, palette.Radius);
                    Handles.color = colour;
                    Handles.DrawWireDisc(point, normal, palette.Radius);
                    Handles.DrawLine(point, point + normal * Mathf.Min(palette.Radius, 1.5f));
                }
                else
                {
                    DrawPlaceGhost(palette, point, normal);
                }
            }

            Handles.BeginGUI();
            var text = mode == PrefabPainterMode.Brush
                ? $"Prefab Painter - Brush {palette.Radius.ToString("0.#", CultureInfo.InvariantCulture)} m   |   drag: paint   Shift: erase   Ctrl + wheel: size   Esc: exit"
                : "Prefab Painter - Place   |   click: place   R: turn 90 degrees   Esc: exit";
            GUI.Label(new Rect(10f, 8f, 700f, 20f), text, EditorStyles.boldLabel);
            Handles.EndGUI();
        }

        private static void DrawPlaceGhost(PrefabPalette palette, Vector3 point, Vector3 normal)
        {
            var items = PrefabPainterState.ItemsInUse();
            if (items.Count == 0)
            {
                return;
            }

            var current = Event.current;
            var plan = Plan(palette, items, ResolvePlacePoint(current, palette, point, normal), normal);
            Handles.color = new Color(0.35f, 0.7f, 1f, 1f);
            if (!BlockoutReplacer.TryMeasure(plan.Prefab, out var bounds))
            {
                Handles.DrawWireDisc(plan.Position, normal, 0.5f);
                return;
            }

            var previousMatrix = Handles.matrix;
            Handles.matrix = Matrix4x4.TRS(plan.Position, plan.Rotation, Vector3.one * plan.Scale);
            Handles.DrawWireCube(bounds.center, bounds.size);
            Handles.matrix = previousMatrix;
            Handles.Label(plan.Position + normal * 0.3f, plan.Prefab.name);
        }
    }
}
