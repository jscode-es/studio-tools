using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Dialogue
{
    /// <summary>
    /// Holds the <see cref="QuestLog"/> of the game and connects it to the world: it gives the rewards of a finished quest,
    /// and keeps the Collect objectives in step with the inventory when the Inventory integration is installed. Put one
    /// in the scene (the Dialogue and Quests window can do it) and use <see cref="Main"/> from anywhere.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/Dialogue/Quest Manager")]
    public sealed class QuestManager : MonoBehaviour
    {
        private static readonly List<QuestManager> s_all = new List<QuestManager>();

        [Tooltip("The dialogues and quests of the project. Empty uses the database in a Resources folder.")]
        [SerializeField] private DialogueDatabase _database;
        [Tooltip("Quests that start by themselves when the scene starts, unless a save already has them.")]
        [SerializeField] private string[] _startingQuests = new string[0];
        [Tooltip("The manager that the dialogues, the console and the tracker use by default.")]
        [SerializeField] private bool _isMain = true;
        [Tooltip("How often, in seconds, Collect objectives look at the inventory.")]
        [SerializeField, Min(0.05f)] private float _syncInterval = 0.25f;

        private QuestLog _log;
        private float _timer;

        /// <summary>The first enabled manager marked as main, or null.</summary>
        public static QuestManager Main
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

        public QuestLog Log
        {
            get
            {
                if (_log == null)
                {
                    _log = CreateLog();
                }

                return _log;
            }
        }

        public event Action<string> QuestStarted;

        public event Action<string> QuestCompleted;

        public event Action<string> QuestFailed;

        /// <summary>Raised after anything in the log changed.</summary>
        public event Action Changed;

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
        }

        private void Start()
        {
            for (var i = 0; i < _startingQuests.Length; i++)
            {
                if (Log.GetState(_startingQuests[i]) == QuestState.NotStarted)
                {
                    Log.Start(_startingQuests[i]);
                }
            }
        }

        private void Update()
        {
            _timer -= Time.unscaledDeltaTime;
            if (_timer > 0f)
            {
                return;
            }

            _timer = _syncInterval;
            var items = DialogueServices.Items;
            if (items != null)
            {
                Log.SyncCollect(items.CountOf);
            }
        }

        public QuestDefinition FindQuest(string questId)
        {
            var database = _database != null ? _database : DialogueDatabase.Default;
            return database != null ? database.TryGetQuest(questId) : null;
        }

        public bool StartQuest(string questId) => Log.Start(questId);

        /// <summary>Finishes a quest. Without <paramref name="force"/> its required objectives must be done.</summary>
        public bool CompleteQuest(string questId, bool force = false) => Log.Complete(questId, force);

        public bool FailQuest(string questId) => Log.Fail(questId);

        public bool AdvanceObjective(string questId, string objectiveId, int amount = 1) => Log.Advance(questId, objectiveId, amount);

        /// <summary>Tells the quests that something happened, for Counter objectives.</summary>
        public void Report(string eventName, int amount = 1)
        {
            Log.Report(eventName, amount);
        }

        /// <summary>Replaces the log with a saved one. Returns how many entries no longer exist and were dropped.</summary>
        public int RestoreLog(QuestLogSnapshot snapshot)
        {
            return Log.Restore(snapshot);
        }

        private QuestLog CreateLog()
        {
            var log = new QuestLog(FindQuest);
            log.Changed += () => Changed?.Invoke();
            log.QuestStarted += id => QuestStarted?.Invoke(id);
            log.QuestFailed += id => QuestFailed?.Invoke(id);
            log.QuestCompleted += id =>
            {
                GiveRewards(id);
                QuestCompleted?.Invoke(id);
            };
            return log;
        }

        private void GiveRewards(string questId)
        {
            var definition = FindQuest(questId);
            if (definition == null || definition.Rewards.Count == 0)
            {
                return;
            }

            var items = DialogueServices.Items;
            if (items == null)
            {
                Debug.LogWarning("Quest '" + questId + "' has rewards but there is no inventory integration, so nothing was given.", this);
                return;
            }

            for (var i = 0; i < definition.Rewards.Count; i++)
            {
                var reward = definition.Rewards[i];
                if (reward == null || string.IsNullOrEmpty(reward.ItemId))
                {
                    continue;
                }

                var added = items.Add(reward.ItemId, reward.Count);
                if (added < reward.Count)
                {
                    Debug.LogWarning("Quest '" + questId + "': only " + added + " of " + reward.Count + " x " + reward.ItemId + " fit in the inventory.", this);
                }
            }
        }
    }
}
