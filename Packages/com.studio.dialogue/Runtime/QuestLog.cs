using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Dialogue
{
    /// <summary>Where a quest is in its life.</summary>
    public enum QuestState
    {
        NotStarted = 0,
        Active = 1,
        Completed = 2,
        Failed = 3
    }

    /// <summary>The progress of one objective, as saved.</summary>
    [Serializable]
    public sealed class ObjectiveProgressData
    {
        public string id = string.Empty;
        public int progress;
    }

    /// <summary>One quest, as saved.</summary>
    [Serializable]
    public sealed class QuestRecordData
    {
        public string id = string.Empty;
        public QuestState state;
        public List<ObjectiveProgressData> objectives = new List<ObjectiveProgressData>();
    }

    /// <summary>The whole quest log and the flags, as saved. Plain data so any save system can store it.</summary>
    [Serializable]
    public sealed class QuestLogSnapshot
    {
        public List<QuestRecordData> quests = new List<QuestRecordData>();
        public List<string> flags = new List<string>();
    }

    /// <summary>
    /// The state of every quest and the story flags. It knows nothing about scenes, inventories or screens: it is given
    /// a way to find a quest definition by id, and everything else comes in through its methods. That keeps the rules
    /// testable and the same in every game.
    /// </summary>
    public sealed class QuestLog
    {
        private sealed class Record
        {
            public QuestState State;
            public readonly Dictionary<string, int> Progress = new Dictionary<string, int>();
        }

        private readonly Func<string, QuestDefinition> _lookup;
        private readonly Dictionary<string, Record> _records = new Dictionary<string, Record>();
        private readonly List<string> _order = new List<string>();
        private readonly HashSet<string> _flags = new HashSet<string>();

        public QuestLog(Func<string, QuestDefinition> lookup)
        {
            _lookup = lookup ?? NoQuest;
        }

        private static QuestDefinition NoQuest(string questId)
        {
            return null;
        }

        /// <summary>Raised after anything changed: a quest, a progress count or a flag.</summary>
        public event Action Changed;

        public event Action<string> QuestStarted;

        public event Action<string> QuestCompleted;

        public event Action<string> QuestFailed;

        /// <summary>The ids of the quests in progress, in the order they were started.</summary>
        public IReadOnlyList<string> ActiveQuestIds
        {
            get
            {
                var result = new List<string>();
                for (var i = 0; i < _order.Count; i++)
                {
                    if (GetState(_order[i]) == QuestState.Active)
                    {
                        result.Add(_order[i]);
                    }
                }

                return result;
            }
        }

        public QuestState GetState(string questId)
        {
            return !string.IsNullOrEmpty(questId) && _records.TryGetValue(questId, out var record) ? record.State : QuestState.NotStarted;
        }

        public int GetProgress(string questId, string objectiveId)
        {
            if (string.IsNullOrEmpty(questId) || string.IsNullOrEmpty(objectiveId) || !_records.TryGetValue(questId, out var record))
            {
                return 0;
            }

            return record.Progress.TryGetValue(objectiveId, out var progress) ? progress : 0;
        }

        public bool IsObjectiveDone(string questId, string objectiveId)
        {
            var definition = _lookup(questId);
            if (definition == null || !definition.TryGetObjective(objectiveId, out var objective))
            {
                return false;
            }

            return GetProgress(questId, objectiveId) >= objective.Required;
        }

        /// <summary>True when the quest is in progress and every required objective is done: it can be handed in.</summary>
        public bool IsReady(string questId)
        {
            if (GetState(questId) != QuestState.Active)
            {
                return false;
            }

            var definition = _lookup(questId);
            if (definition == null)
            {
                return false;
            }

            var objectives = definition.Objectives;
            for (var i = 0; i < objectives.Count; i++)
            {
                var objective = objectives[i];
                if (objective != null && !objective.Optional && GetProgress(questId, objective.Id) < objective.Required)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Starts a quest that has not been started, or restarts a failed one. Returns false when it cannot.</summary>
        public bool Start(string questId)
        {
            var definition = _lookup(questId);
            if (definition == null)
            {
                return false;
            }

            var state = GetState(questId);
            if (state == QuestState.Active || state == QuestState.Completed)
            {
                return false;
            }

            if (!_records.TryGetValue(questId, out var record))
            {
                record = new Record();
                _records[questId] = record;
            }

            record.State = QuestState.Active;
            record.Progress.Clear();
            if (!_order.Contains(questId))
            {
                _order.Add(questId);
            }

            QuestStarted?.Invoke(questId);
            Changed?.Invoke();
            CompleteIfReady(questId);
            return true;
        }

        /// <summary>Adds to an objective of a quest in progress. Returns false when there is nothing to advance.</summary>
        public bool Advance(string questId, string objectiveId, int amount = 1)
        {
            if (amount <= 0 || GetState(questId) != QuestState.Active)
            {
                return false;
            }

            var definition = _lookup(questId);
            if (definition == null || !definition.TryGetObjective(objectiveId, out var objective))
            {
                return false;
            }

            var record = _records[questId];
            var current = record.Progress.TryGetValue(objectiveId, out var value) ? value : 0;
            var next = Mathf.Min(objective.Required, current + amount);
            if (next == current)
            {
                return false;
            }

            record.Progress[objectiveId] = next;
            Changed?.Invoke();
            CompleteIfReady(questId);
            return true;
        }

        /// <summary>Tells the log that a game event happened. Counter objectives that target it advance.</summary>
        public void Report(string eventName, int amount = 1)
        {
            if (string.IsNullOrEmpty(eventName) || amount <= 0)
            {
                return;
            }

            var active = ActiveQuestIds;
            for (var i = 0; i < active.Count; i++)
            {
                var definition = _lookup(active[i]);
                if (definition == null)
                {
                    continue;
                }

                var objectives = definition.Objectives;
                for (var j = 0; j < objectives.Count; j++)
                {
                    var objective = objectives[j];
                    if (objective != null
                        && objective.Kind == QuestObjectiveKind.Counter
                        && string.Equals(objective.Target, eventName, StringComparison.OrdinalIgnoreCase))
                    {
                        Advance(active[i], objective.Id, amount);
                    }
                }
            }
        }

        /// <summary>
        /// Updates the Collect objectives of the quests in progress from what the player carries. Progress only goes up:
        /// spending the item later does not undo an objective that was done.
        /// </summary>
        public void SyncCollect(Func<string, int> countOf)
        {
            if (countOf == null)
            {
                return;
            }

            var active = ActiveQuestIds;
            for (var i = 0; i < active.Count; i++)
            {
                var definition = _lookup(active[i]);
                if (definition == null)
                {
                    continue;
                }

                var objectives = definition.Objectives;
                for (var j = 0; j < objectives.Count; j++)
                {
                    var objective = objectives[j];
                    if (objective == null || objective.Kind != QuestObjectiveKind.Collect || GetState(active[i]) != QuestState.Active)
                    {
                        continue;
                    }

                    var carried = Mathf.Min(objective.Required, countOf(objective.Target));
                    var missing = carried - GetProgress(active[i], objective.Id);
                    if (missing > 0)
                    {
                        Advance(active[i], objective.Id, missing);
                    }
                }
            }
        }

        /// <summary>
        /// Finishes a quest in progress. Without <paramref name="force"/> the required objectives must be done.
        /// </summary>
        public bool Complete(string questId, bool force = false)
        {
            if (GetState(questId) != QuestState.Active || (!force && !IsReady(questId)))
            {
                return false;
            }

            _records[questId].State = QuestState.Completed;
            QuestCompleted?.Invoke(questId);
            Changed?.Invoke();
            return true;
        }

        public bool Fail(string questId)
        {
            if (GetState(questId) != QuestState.Active)
            {
                return false;
            }

            _records[questId].State = QuestState.Failed;
            QuestFailed?.Invoke(questId);
            Changed?.Invoke();
            return true;
        }

        public bool HasFlag(string flag)
        {
            return !string.IsNullOrEmpty(flag) && _flags.Contains(flag);
        }

        public bool SetFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag) || !_flags.Add(flag))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        public bool ClearFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag) || !_flags.Remove(flag))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Forgets every quest and flag.</summary>
        public void Reset()
        {
            _records.Clear();
            _order.Clear();
            _flags.Clear();
            Changed?.Invoke();
        }

        public QuestLogSnapshot ToSnapshot()
        {
            var snapshot = new QuestLogSnapshot();
            for (var i = 0; i < _order.Count; i++)
            {
                var id = _order[i];
                var record = _records[id];
                var data = new QuestRecordData { id = id, state = record.State };
                foreach (var pair in record.Progress)
                {
                    data.objectives.Add(new ObjectiveProgressData { id = pair.Key, progress = pair.Value });
                }

                snapshot.quests.Add(data);
            }

            snapshot.flags.AddRange(_flags);
            snapshot.flags.Sort(StringComparer.Ordinal);
            return snapshot;
        }

        /// <summary>
        /// Replaces the log with a saved one. Quests and objectives that no longer exist are dropped, and progress is
        /// clamped to what the objective requires now. Returns how many entries were dropped.
        /// </summary>
        public int Restore(QuestLogSnapshot snapshot)
        {
            _records.Clear();
            _order.Clear();
            _flags.Clear();

            var dropped = 0;
            if (snapshot != null)
            {
                for (var i = 0; i < snapshot.quests.Count; i++)
                {
                    var data = snapshot.quests[i];
                    var definition = data != null ? _lookup(data.id) : null;
                    if (definition == null || _records.ContainsKey(data.id))
                    {
                        dropped++;
                        continue;
                    }

                    var record = new Record { State = data.state };
                    for (var j = 0; j < data.objectives.Count; j++)
                    {
                        var progress = data.objectives[j];
                        if (progress != null && definition.TryGetObjective(progress.id, out var objective))
                        {
                            record.Progress[progress.id] = Mathf.Clamp(progress.progress, 0, objective.Required);
                        }
                        else
                        {
                            dropped++;
                        }
                    }

                    _records[data.id] = record;
                    _order.Add(data.id);
                }

                for (var i = 0; i < snapshot.flags.Count; i++)
                {
                    if (!string.IsNullOrEmpty(snapshot.flags[i]))
                    {
                        _flags.Add(snapshot.flags[i]);
                    }
                }
            }

            Changed?.Invoke();
            return dropped;
        }

        private void CompleteIfReady(string questId)
        {
            var definition = _lookup(questId);
            if (definition != null && definition.AutoComplete && IsReady(questId))
            {
                Complete(questId);
            }
        }
    }
}
