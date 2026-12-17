using System.Globalization;
using Studio.Runtime.LevelDesign;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>
    /// Lets a preset be dragged from the Blockout Kit window into the scene view. While dragging, a ghost of the piece
    /// shows where it will land (snapped to the grid, standing on whatever is under the mouse); dropping places it.
    /// </summary>
    [InitializeOnLoad]
    public static class BlockoutDragAndDrop
    {
        private const string DragKey = "Studio.BlockoutPreset";
        private static readonly int s_baseColorId = Shader.PropertyToID("_BaseColor");

        private static Mesh s_ghostMesh;
        private static MaterialPropertyBlock s_ghostBlock;
        private static Vector3 s_position;
        private static bool s_hasPosition;

        static BlockoutDragAndDrop()
        {
            SceneView.duringSceneGui -= OnSceneGui;
            SceneView.duringSceneGui += OnSceneGui;
        }

        /// <summary>Starts dragging a preset. Call it from a pointer event in the window.</summary>
        public static void Begin(BlockoutPreset preset)
        {
            ClearGhost();
            s_ghostMesh = new Mesh { name = "Blockout ghost", hideFlags = HideFlags.HideAndDontSave };
            BlockoutMeshBuilder.Build(preset.ToParameters()).ApplyTo(s_ghostMesh);
            Physics.SyncTransforms();

            DragAndDrop.PrepareStartDrag();
            DragAndDrop.SetGenericData(DragKey, preset);
            DragAndDrop.objectReferences = new Object[0];
            DragAndDrop.StartDrag("Blockout: " + preset.Name);
        }

        private static void OnSceneGui(SceneView sceneView)
        {
            var preset = DragAndDrop.GetGenericData(DragKey) as BlockoutPreset;
            if (preset == null)
            {
                return;
            }

            var current = Event.current;
            switch (current.type)
            {
                case EventType.DragUpdated:
                    s_position = ResolvePosition(current.mousePosition);
                    s_hasPosition = true;
                    DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                    current.Use();
                    sceneView.Repaint();
                    break;

                case EventType.DragPerform:
                    DragAndDrop.AcceptDrag();
                    Physics.SyncTransforms();
                    BlockoutPlacer.PlaceAt(preset, ResolvePosition(current.mousePosition));
                    ClearGhost();
                    current.Use();
                    sceneView.Repaint();
                    break;

                case EventType.DragExited:
                    ClearGhost();
                    sceneView.Repaint();
                    break;

                case EventType.Repaint:
                    if (s_hasPosition)
                    {
                        DrawGhost(sceneView, preset);
                    }

                    break;
            }
        }

        private static Vector3 ResolvePosition(Vector2 mousePosition)
        {
            var ray = HandleUtility.GUIPointToWorldRay(mousePosition);
            var hit = Physics.Raycast(ray, out var info, 10000f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return BlockoutDropPlacement.Resolve(ray, BlockoutSettings.instance.GridSize, hit, hit ? info.point : Vector3.zero, hit ? info.normal : Vector3.up);
        }

        private static void DrawGhost(SceneView sceneView, BlockoutPreset preset)
        {
            var matrix = Matrix4x4.TRS(s_position, Quaternion.identity, Vector3.one);
            var colour = BlockoutSettings.instance.GetRoleColor(preset.Role);
            var ghostColour = new Color(colour.r, colour.g, colour.b, 0.45f);

            // The translucent mesh is a bonus; the outline and label below are always drawn.
            var material = BlockoutMaterials.Get(true);
            if (material != null && s_ghostMesh != null)
            {
                if (s_ghostBlock == null)
                {
                    s_ghostBlock = new MaterialPropertyBlock();
                }

                s_ghostBlock.SetColor(s_baseColorId, ghostColour);
                Graphics.DrawMesh(s_ghostMesh, matrix, material, 0, sceneView.camera, 0, s_ghostBlock);
            }

            var previousMatrix = Handles.matrix;
            var previousColour = Handles.color;
            Handles.matrix = matrix;
            Handles.color = new Color(colour.r, colour.g, colour.b, 1f);
            Handles.DrawWireCube(new Vector3(0f, preset.Size.y / 2f, 0f), preset.Size);
            Handles.matrix = previousMatrix;
            Handles.color = previousColour;

            var size = preset.Size;
            Handles.Label(
                s_position + Vector3.up * (size.y + 0.3f),
                $"{preset.Name}  {Format(size.x)} x {Format(size.y)} x {Format(size.z)} m");
        }

        private static string Format(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        private static void ClearGhost()
        {
            s_hasPosition = false;
            if (s_ghostMesh != null)
            {
                Object.DestroyImmediate(s_ghostMesh);
            }

            s_ghostMesh = null;
        }
    }
}
