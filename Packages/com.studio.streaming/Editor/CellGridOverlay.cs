using Studio.Runtime.Streaming;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Studio.Editor.Modules.Streaming
{
    /// <summary>
    /// Draws the cells of the Streaming World in the Scene view as flat squares: grey when the cell scene is closed, blue
    /// when it is open (or loaded in Play mode), with the cell coordinates. Only the cells near the Scene view pivot are
    /// drawn, so a world with thousands of cells stays cheap.
    /// </summary>
    [InitializeOnLoad]
    internal static class CellGridOverlay
    {
        private const int MaxDrawn = 400;

        static CellGridOverlay()
        {
            SceneView.duringSceneGui += Draw;
        }

        private static void Draw(SceneView view)
        {
            if (Event.current.type != EventType.Repaint || !StreamingEditorSettings.instance.ShowGridInSceneView)
            {
                return;
            }

            var world = StreamingProject.FindWorld();
            if (world == null || world.CellSize <= 0f)
            {
                return;
            }

            var pivot = view.pivot;
            var reach = Mathf.Max(world.CellSize * 12f, view.size * 4f);
            var drawn = 0;
            var origin = world.Origin;
            var previousZTest = Handles.zTest;
            Handles.zTest = UnityEngine.Rendering.CompareFunction.Always;

            for (var i = 0; i < world.Cells.Count && drawn < MaxDrawn; i++)
            {
                var entry = world.Cells[i];
                var centre = new Vector3(
                    origin.x + (entry.X + 0.5f) * world.CellSize,
                    pivot.y,
                    origin.y + (entry.Z + 0.5f) * world.CellSize);
                if (Mathf.Abs(centre.x - pivot.x) > reach || Mathf.Abs(centre.z - pivot.z) > reach)
                {
                    continue;
                }

                var open = false;
                for (var s = 0; s < entry.Scenes.Count && !open; s++)
                {
                    var scene = SceneManager.GetSceneByPath(entry.Scenes[s].Scene);
                    open = scene.IsValid() && scene.isLoaded;
                }

                Handles.color = open ? new Color(0.3f, 0.6f, 1f, 0.9f) : new Color(0.6f, 0.6f, 0.6f, 0.6f);
                Handles.DrawWireCube(centre, new Vector3(world.CellSize, 0f, world.CellSize));
                Handles.Label(centre, entry.X + "," + entry.Z + (open ? "  open" : string.Empty));
                drawn++;
            }

            Handles.zTest = previousZTest;
        }
    }
}
