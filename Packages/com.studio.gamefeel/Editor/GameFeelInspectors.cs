using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.GameFeel;
using UnityEditor;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.GameFeelTools
{
    [CustomEditor(typeof(CameraShaker))]
    internal sealed class CameraShakerInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            return StudioInspector.Build(this, report =>
            {
                var offset = serializedObject.FindProperty("_maxOffset");
                var angle = serializedObject.FindProperty("_maxAngle");
                var decay = serializedObject.FindProperty("_decay");
                if (offset == null || angle == null || decay == null)
                {
                    return;
                }

                GameFeelChecks.EvaluateShaker(report, offset.vector3Value, angle.vector3Value, decay.floatValue);
            });
        }
    }

    [CustomEditor(typeof(GameFeelPreset))]
    internal sealed class GameFeelPresetInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            return StudioInspector.Build(this, report =>
            {
                var shake = serializedObject.FindProperty("_shake");
                var duration = serializedObject.FindProperty("_hitStopDuration");
                var scale = serializedObject.FindProperty("_hitStopTimeScale");
                if (shake == null || duration == null || scale == null)
                {
                    return;
                }

                GameFeelChecks.EvaluatePreset(report, shake.floatValue, duration.floatValue, scale.floatValue);
            });
        }
    }
}
