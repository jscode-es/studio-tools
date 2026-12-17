using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.Streaming;
using UnityEditor;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Streaming
{
    /// <summary>The checks of the World Streamer Inspector, as plain values so they can be tested.</summary>
    public static class WorldStreamerChecks
    {
        public static void Evaluate(StudioInspectorReport report, bool hasWorld, bool hasFocus, bool floatingOrigin, int shiftedCount, int streamersInScene)
        {
            report
                .When(!hasWorld, StudioMessageSeverity.Error, "No Streaming World is assigned, so no cell is ever loaded. Assign one, or create it in Studio > World Building > World Streaming.")
                .When(!hasFocus, StudioMessageSeverity.Warning, "No Focus is assigned. Nothing streams until a Focus is set here or from code. Drag the player, or the camera of a fly-through.")
                .When(floatingOrigin && shiftedCount == 0, StudioMessageSeverity.Info, "Floating Origin moves the Focus's root object and the cell scenes. Add the camera rig, effects and anything else outside the cells to 'Shifted With Origin', or it is left behind when the world shifts.")
                .When(streamersInScene > 1, StudioMessageSeverity.Warning, "There are " + streamersInScene + " World Streamers in the scene. Only one should be active, because the Debug Console and the other modules talk to a single streamer.");
        }
    }

    [CustomEditor(typeof(WorldStreamer))]
    internal sealed class WorldStreamerInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            return StudioInspector.Build(this, report =>
            {
                var world = serializedObject.FindProperty("_world");
                var focus = serializedObject.FindProperty("_focus");
                var shifted = serializedObject.FindProperty("_shiftedWithOrigin");
                var floating = serializedObject.FindProperty("_floatingOrigin");
                var streamers = UnityEngine.Object.FindObjectsByType<WorldStreamer>(UnityEngine.FindObjectsInactive.Exclude).Length;

                WorldStreamerChecks.Evaluate(
                    report,
                    world != null && world.objectReferenceValue != null,
                    focus != null && focus.objectReferenceValue != null,
                    floating != null && floating.boolValue,
                    shifted != null ? shifted.arraySize : 0,
                    streamers);
            });
        }
    }
}
