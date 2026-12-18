using UnityEngine;

namespace Studio.Runtime.GameFeel
{
    /// <summary>
    /// Lets a designer play game feel without code: connect a UnityEvent (an animation event, a button, the On Interacted
    /// of an interactable) to <see cref="Play()"/>, with the preset chosen here.
    /// </summary>
    [AddComponentMenu("Studio/Game Feel/Game Feel Trigger")]
    public sealed class GameFeelTrigger : MonoBehaviour
    {
        [SerializeField] private GameFeelPreset _preset;

        [Tooltip("Play the preset as soon as this object is enabled, for example an explosion prefab.")]
        [SerializeField] private bool _playOnEnable;

        public GameFeelPreset Preset => _preset;

        private void OnEnable()
        {
            if (_playOnEnable)
            {
                Play();
            }
        }

        /// <summary>Plays the preset of this component.</summary>
        public void Play()
        {
            GameFeel.Play(_preset);
        }

        /// <summary>Plays another preset. Handy from a UnityEvent that passes an asset.</summary>
        public void Play(GameFeelPreset preset)
        {
            GameFeel.Play(preset);
        }

        /// <summary>Only the camera shake, with the trauma given here.</summary>
        public void Shake(float trauma)
        {
            GameFeel.Shake(trauma);
        }

        /// <summary>Only the hit-stop, freezing the game for the seconds given here.</summary>
        public void HitStop(float seconds)
        {
            GameFeel.HitStop(seconds, 0f);
        }
    }
}
