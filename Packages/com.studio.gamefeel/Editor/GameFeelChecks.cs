using Studio.Editor.Core;
using UnityEngine;

namespace Studio.Editor.Modules.GameFeelTools
{
    /// <summary>The checks of the Game Feel Inspectors, as plain values so they can be tested.</summary>
    public static class GameFeelChecks
    {
        public static void EvaluateShaker(StudioInspectorReport report, Vector3 maxOffset, Vector3 maxAngle, float decay)
        {
            report.When(
                maxOffset == Vector3.zero && maxAngle == Vector3.zero,
                StudioMessageSeverity.Warning,
                "Max Offset and Max Angle are both zero, so the camera will never move.");
            report.When(
                decay < 0.2f,
                StudioMessageSeverity.Info,
                "With this Decay a hit shakes the camera for more than " + Mathf.CeilToInt(1f / Mathf.Max(0.01f, decay)) + " seconds. Around 1 to 2 feels right for most hits.");
        }

        public static void EvaluatePreset(StudioInspectorReport report, float shake, float hitStopDuration, float hitStopTimeScale)
        {
            report.When(
                shake <= 0f && hitStopDuration <= 0f,
                StudioMessageSeverity.Info,
                "Shake is 0 and Hit Stop Duration is 0, so this preset does nothing.");
            report.When(
                hitStopDuration > 0.3f,
                StudioMessageSeverity.Warning,
                "A hit-stop longer than 0.3 seconds feels like the game froze. Around 0.05 to 0.12 is a hit.");
            report.When(
                hitStopDuration > 0f && hitStopTimeScale >= 1f,
                StudioMessageSeverity.Info,
                "Hit Stop Time Scale is 1, the normal speed, so the hit-stop has no effect.");
        }
    }
}
