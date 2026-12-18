using UnityEngine;

namespace Studio.Runtime.GameFeel
{
    /// <summary>
    /// Applies the hit-stop to <see cref="Time.timeScale"/> and gives it back. It keeps the speed the game had, and when
    /// something else changed the time scale in the meantime (a pause menu) it leaves that alone instead of overwriting it.
    /// </summary>
    internal sealed class HitStopper : MonoBehaviour
    {
        private static HitStopper s_instance;

        private readonly HitStopTimer _timer = new HitStopTimer();
        private float _saved = 1f;
        private float _applied = 1f;

        public static bool IsActive => s_instance != null && s_instance._timer.IsActive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_instance = null;
        }

        public static void Begin(float duration, float timeScale)
        {
            if (duration <= 0f || (Time.timeScale <= 0f && !IsActive))
            {
                // Nothing to do, or the game is paused: a hit-stop must not un-pause it later.
                return;
            }

            if (s_instance == null)
            {
                var holder = new GameObject("[Studio Game Feel]") { hideFlags = HideFlags.HideInHierarchy };
                DontDestroyOnLoad(holder);
                s_instance = holder.AddComponent<HitStopper>();
            }

            s_instance.Apply(duration, timeScale);
        }

        private void Apply(float duration, float timeScale)
        {
            if (!_timer.IsActive)
            {
                _saved = Time.timeScale;
            }

            _timer.Begin(duration, timeScale);
            _applied = _timer.Scale;
            Time.timeScale = _applied;
        }

        private void Update()
        {
            if (!_timer.IsActive)
            {
                return;
            }

            if (!Mathf.Approximately(Time.timeScale, _applied))
            {
                // Someone else took over the time scale: let go without touching it.
                _timer.Cancel();
                return;
            }

            if (_timer.Tick(Time.unscaledDeltaTime))
            {
                Time.timeScale = _saved;
            }
        }

        private void OnDisable()
        {
            if (_timer.IsActive && Mathf.Approximately(Time.timeScale, _applied))
            {
                Time.timeScale = _saved;
            }

            _timer.Cancel();
        }
    }
}
