using Studio.Runtime.Sound;
using UnityEngine;

namespace Studio.Runtime.Interaction
{
    /// <summary>
    /// Plays Sound Events from the Studio Audio Manager when an <see cref="Interactable"/> is used, refused, or
    /// changes state. It only exists when the Audio Manager (com.studio.sound) is installed.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Interactable))]
    [AddComponentMenu("Studio/Interaction/Interactable Sound")]
    public sealed class InteractableSound : MonoBehaviour
    {
        [SerializeField] private SoundEvent _interacted;
        [SerializeField] private SoundEvent _denied;
        [SerializeField] private SoundEvent _opened;
        [SerializeField] private SoundEvent _closed;

        private Interactable _interactable;

        private void OnEnable()
        {
            _interactable = GetComponent<Interactable>();
            _interactable.OnInteracted.AddListener(HandleInteracted);
            _interactable.OnDenied.AddListener(HandleDenied);
            _interactable.OnStateChanged.AddListener(HandleStateChanged);
        }

        private void OnDisable()
        {
            if (_interactable == null)
            {
                return;
            }

            _interactable.OnInteracted.RemoveListener(HandleInteracted);
            _interactable.OnDenied.RemoveListener(HandleDenied);
            _interactable.OnStateChanged.RemoveListener(HandleStateChanged);
        }

        private void HandleInteracted(Interactor interactor)
        {
            Play(_interacted);
        }

        private void HandleDenied(string reason)
        {
            Play(_denied);
        }

        private void HandleStateChanged(bool active)
        {
            Play(active ? _opened : _closed);
        }

        private void Play(SoundEvent soundEvent)
        {
            if (soundEvent != null)
            {
                StudioAudio.Play(soundEvent, transform.position);
            }
        }
    }
}
