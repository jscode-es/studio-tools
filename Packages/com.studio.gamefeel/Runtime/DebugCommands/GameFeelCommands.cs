#if UNITY_EDITOR || DEBUG
using Studio.Runtime.Diagnostics;
using UnityEngine.Scripting;

namespace Studio.Runtime.GameFeel.DebugCommands
{
    /// <summary>Debug Console commands to try the camera shake and the hit-stop (only present when the Studio Debug Console package is installed).</summary>
    internal static class GameFeelCommands
    {
        [Preserve]
        [StudioCommand("shake", Description = "Shakes the camera with this much trauma, 0 to 1 (default 0.5): shake 0.8.")]
        private static string Shake(float trauma = 0.5f)
        {
            if (CameraShaker.Active.Count == 0)
            {
                return "No Camera Shaker is enabled in the scene.";
            }

            GameFeel.Shake(trauma);
            return "Shake " + trauma.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + " on " + CameraShaker.Active.Count + " camera(s).";
        }

        [Preserve]
        [StudioCommand("hitstop", Description = "Freezes the game for some real seconds, or slows it down: hitstop 0.1 [timeScale].")]
        private static string HitStop(float seconds = 0.1f, float timeScale = 0f)
        {
            GameFeel.HitStop(seconds, timeScale);
            return "Hit-stop " + seconds.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " s.";
        }
    }
}
#endif
