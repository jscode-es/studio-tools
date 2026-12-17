using UnityEngine;

namespace Studio.Runtime.Dialogue
{
    /// <summary>
    /// Starts a dialogue from a UnityEvent, an animation event, a trigger volume or your own code: call
    /// <see cref="Play"/>. Without code, connect it to the On Interacted event of an Interactable (or use the Dialogue
    /// Interactable of the Interaction integration, which does it for you).
    /// </summary>
    [AddComponentMenu("Studio/Dialogue/Dialogue Trigger")]
    public sealed class DialogueTrigger : MonoBehaviour
    {
        [SerializeField] private DialogueGraph _dialogue;
        [Tooltip("Used when no dialogue is assigned: the id of a dialogue in the database.")]
        [SerializeField] private string _dialogueId = string.Empty;
        [SerializeField] private bool _playOnStart;
        [Tooltip("Play only the first time.")]
        [SerializeField] private bool _once;

        private bool _played;

        public DialogueGraph Dialogue => _dialogue;

        private void Start()
        {
            if (_playOnStart)
            {
                Play();
            }
        }

        /// <summary>Starts the dialogue. Returns false when there is nothing to play or another conversation is running.</summary>
        public bool Play()
        {
            if (_once && _played)
            {
                return false;
            }

            var runner = DialogueRunner.Main;
            if (runner == null)
            {
                Debug.LogWarning("There is no Dialogue Runner in the scene, so '" + name + "' cannot start a dialogue.", this);
                return false;
            }

            var started = _dialogue != null ? runner.Play(_dialogue) : runner.Play(_dialogueId);
            if (started)
            {
                _played = true;
            }

            return started;
        }
    }
}
