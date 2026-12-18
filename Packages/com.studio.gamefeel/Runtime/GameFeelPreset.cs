using UnityEngine;

namespace Studio.Runtime.GameFeel
{
    /// <summary>A combination of shake and hit-stop with a name, kept as an asset so every hit of the same kind feels the same.</summary>
    [CreateAssetMenu(menuName = "Studio/Game Feel/Preset", fileName = "GameFeelPreset")]
    public sealed class GameFeelPreset : ScriptableObject
    {
        [Tooltip("How much trauma to add to the camera shake, from 0 (none) to 1 (the most). It adds up with other hits.")]
        [SerializeField, Range(0f, 1f)] private float _shake = 0.4f;

        [Tooltip("Seconds of real time the game is frozen or slowed. 0 for none. Around 0.05 to 0.12 feels like a hit.")]
        [SerializeField, Min(0f)] private float _hitStopDuration;

        [Tooltip("The speed of the game during the hit-stop: 0 freezes it, 0.2 is slow motion.")]
        [SerializeField, Range(0f, 1f)] private float _hitStopTimeScale;

        public float Shake => _shake;

        public float HitStopDuration => _hitStopDuration;

        public float HitStopTimeScale => _hitStopTimeScale;

        /// <summary>Plays the shake and the hit-stop.</summary>
        public void Play()
        {
            GameFeel.Play(this);
        }

        public void Configure(float shake, float hitStopDuration, float hitStopTimeScale)
        {
            _shake = Mathf.Clamp01(shake);
            _hitStopDuration = Mathf.Max(0f, hitStopDuration);
            _hitStopTimeScale = Mathf.Clamp01(hitStopTimeScale);
        }
    }
}
