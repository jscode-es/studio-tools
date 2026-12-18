using UnityEngine;

namespace Studio.Runtime.GameFeel
{
    /// <summary>
    /// The one place to ask for game feel: <c>GameFeel.Shake(0.4f)</c>, <c>GameFeel.HitStop(0.08f)</c> or
    /// <c>GameFeel.Play(preset)</c>. It does nothing when there is no camera shaker, so the game code can call it without checking.
    /// </summary>
    public static class GameFeel
    {
        /// <summary>Adds trauma (0 to 1) to every camera shaker. A light hit is about 0.2, a heavy one 0.5, an explosion 0.8.</summary>
        public static void Shake(float trauma)
        {
            var shakers = CameraShaker.Active;
            for (var i = 0; i < shakers.Count; i++)
            {
                shakers[i].AddTrauma(trauma);
            }
        }

        /// <summary>
        /// Freezes (<paramref name="timeScale"/> 0) or slows the game for <paramref name="duration"/> real seconds, then gives
        /// back the speed it had. While the game is paused it does nothing.
        /// </summary>
        public static void HitStop(float duration, float timeScale = 0f)
        {
            HitStopper.Begin(duration, timeScale);
        }

        /// <summary>Slow motion: the same as <see cref="HitStop"/> with a speed above 0, named for what it is used for.</summary>
        public static void SlowMotion(float duration, float timeScale = 0.25f)
        {
            HitStopper.Begin(duration, Mathf.Max(0.01f, timeScale));
        }

        public static void Play(GameFeelPreset preset)
        {
            if (preset == null)
            {
                return;
            }

            if (preset.Shake > 0f)
            {
                Shake(preset.Shake);
            }

            if (preset.HitStopDuration > 0f)
            {
                HitStop(preset.HitStopDuration, preset.HitStopTimeScale);
            }
        }

        /// <summary>True while a hit-stop or slow motion is running.</summary>
        public static bool IsHitStopActive => HitStopper.IsActive;
    }
}
