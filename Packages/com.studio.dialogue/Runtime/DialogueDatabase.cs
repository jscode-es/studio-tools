using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Dialogue
{
    /// <summary>
    /// The dialogues and quests of the project, so they can be found by id at run time (from the console, from a
    /// trigger by id, and by the quest log). The one called <c>StudioDialogueDatabase</c> inside a Resources folder is
    /// used when nothing else is assigned. Create it from the Dialogue and Quests window.
    /// </summary>
    [CreateAssetMenu(fileName = "StudioDialogueDatabase", menuName = "Studio/Dialogue Database", order = 2)]
    public sealed class DialogueDatabase : ScriptableObject
    {
        public const string ResourceName = "StudioDialogueDatabase";

        [SerializeField] private List<DialogueGraph> _dialogues = new List<DialogueGraph>();
        [SerializeField] private List<QuestDefinition> _quests = new List<QuestDefinition>();

        private static DialogueDatabase s_default;

        /// <summary>The database in a Resources folder, or null when the project has none.</summary>
        public static DialogueDatabase Default
        {
            get
            {
                if (s_default == null)
                {
                    s_default = Resources.Load<DialogueDatabase>(ResourceName);
                }

                return s_default;
            }
        }

        public IReadOnlyList<DialogueGraph> Dialogues => _dialogues;

        public IReadOnlyList<QuestDefinition> Quests => _quests;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_default = null;
        }

        public DialogueGraph TryGetDialogue(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            for (var i = 0; i < _dialogues.Count; i++)
            {
                if (_dialogues[i] != null && _dialogues[i].Id == id)
                {
                    return _dialogues[i];
                }
            }

            return null;
        }

        public QuestDefinition TryGetQuest(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            for (var i = 0; i < _quests.Count; i++)
            {
                if (_quests[i] != null && _quests[i].Id == id)
                {
                    return _quests[i];
                }
            }

            return null;
        }

        public bool Add(DialogueGraph dialogue)
        {
            if (dialogue == null || _dialogues.Contains(dialogue))
            {
                return false;
            }

            _dialogues.Add(dialogue);
            return true;
        }

        public bool Add(QuestDefinition quest)
        {
            if (quest == null || _quests.Contains(quest))
            {
                return false;
            }

            _quests.Add(quest);
            return true;
        }

        public bool Remove(DialogueGraph dialogue)
        {
            return _dialogues.Remove(dialogue);
        }

        public bool Remove(QuestDefinition quest)
        {
            return _quests.Remove(quest);
        }

        /// <summary>Drops the entries whose asset was deleted.</summary>
        public int RemoveMissing()
        {
            var removed = _dialogues.RemoveAll(entry => entry == null);
            removed += _quests.RemoveAll(entry => entry == null);
            return removed;
        }
    }
}
