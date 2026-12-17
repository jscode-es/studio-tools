using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Dialogue
{
    /// <summary>
    /// Plays dialogues. Put one in the scene (the Dialogue and Quests window can do it), start a conversation with
    /// <see cref="Play(DialogueGraph)"/> and show it with a <see cref="DialogueView"/> or with your own UI listening to
    /// <see cref="StepChanged"/>. One conversation runs at a time.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/Dialogue/Dialogue Runner")]
    public sealed class DialogueRunner : MonoBehaviour
    {
        private static readonly List<DialogueRunner> s_all = new List<DialogueRunner>();

        [Tooltip("The dialogues and quests of the project. Empty uses the database in a Resources folder.")]
        [SerializeField] private DialogueDatabase _database;
        [Tooltip("The runner that triggers and the console use by default.")]
        [SerializeField] private bool _isMain = true;

        private DialogueSession _session;
        private DialogueGraph _graph;
        private IDialogueContext _context = new DefaultDialogueContext();

        /// <summary>The first enabled runner marked as main, or null.</summary>
        public static DialogueRunner Main
        {
            get
            {
                for (var i = 0; i < s_all.Count; i++)
                {
                    if (s_all[i] != null && s_all[i]._isMain)
                    {
                        return s_all[i];
                    }
                }

                return null;
            }
        }

        /// <summary>True while any runner is playing a conversation. Use it to pause the player's controls.</summary>
        public static bool AnyRunning
        {
            get
            {
                for (var i = 0; i < s_all.Count; i++)
                {
                    if (s_all[i] != null && s_all[i].IsRunning)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool IsRunning => _session != null && _session.IsRunning;

        public DialogueGraph Graph => IsRunning ? _graph : null;

        /// <summary>What is on screen now, or null.</summary>
        public DialogueStep Current => _session != null ? _session.Current : null;

        public event Action<DialogueGraph> Started;

        public event Action<DialogueStep> StepChanged;

        /// <summary>Raised when a conversation ends, with its graph.</summary>
        public event Action<DialogueGraph> Ended;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_all.Clear();
        }

        private void OnEnable()
        {
            if (!s_all.Contains(this))
            {
                s_all.Add(this);
            }
        }

        private void OnDisable()
        {
            s_all.Remove(this);
            if (IsRunning)
            {
                _session.Cancel();
            }
        }

        /// <summary>Replaces how conditions, actions and texts reach the game. Use it for your own rules or for tests.</summary>
        public void SetContext(IDialogueContext context)
        {
            _context = context ?? new DefaultDialogueContext();
        }

        public DialogueGraph Find(string dialogueId)
        {
            var database = _database != null ? _database : DialogueDatabase.Default;
            return database != null ? database.TryGetDialogue(dialogueId) : null;
        }

        /// <summary>Starts a dialogue by its id. Returns false when it does not exist or another one is running.</summary>
        public bool Play(string dialogueId)
        {
            return Play(Find(dialogueId));
        }

        /// <summary>Starts a dialogue. Returns false when there is none or another one is running.</summary>
        public bool Play(DialogueGraph graph)
        {
            if (graph == null || IsRunning)
            {
                return false;
            }

            _graph = graph;
            _session = new DialogueSession(graph, _context);
            _session.StepChanged += step => StepChanged?.Invoke(step);
            _session.Ended += OnSessionEnded;
            Started?.Invoke(graph);
            _session.Start();
            return true;
        }

        public void Advance()
        {
            if (_session != null)
            {
                _session.Advance();
            }
        }

        /// <summary>Picks an answer by its position in the list of the current step.</summary>
        public void Choose(int position)
        {
            if (_session != null)
            {
                _session.Choose(position);
            }
        }

        public void Cancel()
        {
            if (_session != null)
            {
                _session.Cancel();
            }
        }

        private void OnSessionEnded()
        {
            var graph = _graph;
            var problem = _session != null ? _session.Problem : null;
            if (!string.IsNullOrEmpty(problem))
            {
                Debug.LogWarning("Dialogue '" + (graph != null ? graph.Id : "?") + "': " + problem, this);
            }

            Ended?.Invoke(graph);
        }
    }
}
