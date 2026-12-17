using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Dialogue
{
    /// <summary>How the progress of an objective is measured.</summary>
    public enum QuestObjectiveKind
    {
        /// <summary>Advanced by hand: from a dialogue action or from code.</summary>
        Manual = 0,

        /// <summary>The player carries the item named in Target. Needs the Inventory integration.</summary>
        Collect = 1,

        /// <summary>The game event named in Target happens (a kill, a visit, a delivery). Count how many times in Required.</summary>
        Counter = 2
    }

    /// <summary>One thing the player has to do to finish a quest.</summary>
    [Serializable]
    public sealed class QuestObjective
    {
        [Tooltip("A unique id inside the quest, such as 'find-key'.")]
        [SerializeField] private string _id = string.Empty;
        [Tooltip("What the player sees in the quest tracker.")]
        [SerializeField] private string _description = string.Empty;
        [SerializeField] private QuestObjectiveKind _kind;
        [Tooltip("Collect: the item id. Counter: the event name. Manual: not used.")]
        [SerializeField] private string _target = string.Empty;
        [SerializeField, Min(1)] private int _required = 1;
        [Tooltip("An optional objective is shown but the quest can finish without it.")]
        [SerializeField] private bool _optional;

        public QuestObjective()
        {
        }

        public QuestObjective(string id, string description, QuestObjectiveKind kind, string target, int required, bool optional = false)
        {
            _id = id ?? string.Empty;
            _description = description ?? string.Empty;
            _kind = kind;
            _target = target ?? string.Empty;
            _required = Mathf.Max(1, required);
            _optional = optional;
        }

        public string Id => _id;

        public string Description => _description;

        public QuestObjectiveKind Kind => _kind;

        public string Target => _target;

        public int Required => Mathf.Max(1, _required);

        public bool Optional => _optional;
    }

    /// <summary>An item given when a quest is finished.</summary>
    [Serializable]
    public sealed class QuestReward
    {
        [SerializeField] private string _itemId = string.Empty;
        [SerializeField, Min(1)] private int _count = 1;

        public QuestReward()
        {
        }

        public QuestReward(string itemId, int count)
        {
            _itemId = itemId ?? string.Empty;
            _count = Mathf.Max(1, count);
        }

        public string ItemId => _itemId;

        public int Count => Mathf.Max(1, _count);
    }

    /// <summary>
    /// A quest: a title, some objectives and rewards. Create one with <c>Assets &gt; Create &gt; Studio &gt; Quest</c> or
    /// from the Dialogue and Quests window.
    /// </summary>
    [CreateAssetMenu(fileName = "Quest", menuName = "Studio/Quest", order = 1)]
    public sealed class QuestDefinition : ScriptableObject
    {
        [Tooltip("The id used to start the quest from a dialogue, from code and from the console, such as 'find-the-key'.")]
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _title = string.Empty;
        [TextArea(2, 6)]
        [SerializeField] private string _description = string.Empty;
        [Tooltip("Finish the quest as soon as every required objective is done. Off keeps it ready until a dialogue hands it in.")]
        [SerializeField] private bool _autoComplete = true;
        [SerializeField] private List<QuestObjective> _objectives = new List<QuestObjective>();
        [SerializeField] private List<QuestReward> _rewards = new List<QuestReward>();

        public string Id => _id;

        public string Title => string.IsNullOrEmpty(_title) ? name : _title;

        public string Description => _description;

        public bool AutoComplete => _autoComplete;

        public IReadOnlyList<QuestObjective> Objectives => _objectives;

        public IReadOnlyList<QuestReward> Rewards => _rewards;

        public bool TryGetObjective(string objectiveId, out QuestObjective objective)
        {
            objective = null;
            if (string.IsNullOrEmpty(objectiveId))
            {
                return false;
            }

            for (var i = 0; i < _objectives.Count; i++)
            {
                if (_objectives[i] != null && _objectives[i].Id == objectiveId)
                {
                    objective = _objectives[i];
                    return true;
                }
            }

            return false;
        }

        /// <summary>Sets everything at once. Used by the editor tools and by tests.</summary>
        public void Configure(
            string id,
            string title,
            string description,
            bool autoComplete,
            IEnumerable<QuestObjective> objectives,
            IEnumerable<QuestReward> rewards = null)
        {
            _id = id ?? string.Empty;
            _title = title ?? string.Empty;
            _description = description ?? string.Empty;
            _autoComplete = autoComplete;
            _objectives = objectives != null ? new List<QuestObjective>(objectives) : new List<QuestObjective>();
            _rewards = rewards != null ? new List<QuestReward>(rewards) : new List<QuestReward>();
        }

        public void SetIdentity(string id, string title)
        {
            _id = id ?? string.Empty;
            _title = title ?? string.Empty;
        }
    }
}
