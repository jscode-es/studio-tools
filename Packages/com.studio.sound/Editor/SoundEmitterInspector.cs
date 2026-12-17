using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.Sound;
using UnityEditor;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.SoundEvents
{
    /// <summary>The checks of the Sound Emitter Inspector, as plain values so they can be tested.</summary>
    public static class SoundEmitterChecks
    {
        public static void Evaluate(StudioInspectorReport report, bool hasEvent, float volumeScale)
        {
            report
                .When(!hasEvent, StudioMessageSeverity.Warning, "No Sound Event is assigned, so Play does nothing. Assign one from Studio > Audio > Audio Manager.")
                .When(hasEvent && volumeScale <= 0f, StudioMessageSeverity.Warning, "Volume Scale is 0, so the sound plays in silence.");
        }
    }

    [CustomEditor(typeof(SoundEmitter))]
    internal sealed class SoundEmitterInspector : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            return StudioInspector.Build(this, report =>
            {
                var soundEvent = serializedObject.FindProperty("_soundEvent");
                var volume = serializedObject.FindProperty("_volumeScale");
                SoundEmitterChecks.Evaluate(
                    report,
                    soundEvent != null && soundEvent.objectReferenceValue != null,
                    volume != null ? volume.floatValue : 1f);
            });
        }
    }
}
