using Studio.Runtime.Interaction;
using UnityEngine;

namespace Studio.Runtime.Dialogue
{
    /// <summary>
    /// An <see cref="Interactable"/> that starts a dialogue when the player uses it: a person to talk to, a sign, a
    /// terminal. It is refused while another conversation is running. It only exists when the Interaction System
    /// (com.studio.interaction) is installed.
    /// </summary>
    [AddComponentMenu("Studio/Dialogue/Dialogue Interactable")]
    public sealed class DialogueInteractable : Interactable
    {
        [SerializeField] private DialogueGraph _dialogue;
        [Tooltip("Used when no dialogue is assigned: the id of a dialogue in the database.")]
        [SerializeField] private string _dialogueId = string.Empty;
        [SerializeField] private string _busyMessage = "Busy";

        public DialogueGraph Dialogue => _dialogue;

        private void Reset()
        {
            SetKind(InteractionKind.Talk);
        }

        private void OnEnable()
        {
            OnInteracted.RemoveListener(StartDialogue);
            OnInteracted.AddListener(StartDialogue);
        }

        protected override bool CheckCustomCondition(Interactor interactor, out string reason)
        {
            reason = string.Empty;
            var runner = DialogueRunner.Main;
            if (runner == null)
            {
                reason = "Nobody to talk to";
                return false;
            }

            if (runner.IsRunning)
            {
                reason = _busyMessage;
                return false;
            }

            return true;
        }

        private void StartDialogue(Interactor interactor)
        {
            var runner = DialogueRunner.Main;
            if (runner == null)
            {
                return;
            }

            if (_dialogue != null)
            {
                runner.Play(_dialogue);
            }
            else
            {
                runner.Play(_dialogueId);
            }
        }
    }
}
