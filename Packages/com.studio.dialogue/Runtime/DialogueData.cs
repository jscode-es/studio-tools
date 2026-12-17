using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Dialogue
{
    /// <summary>What a node of a dialogue does.</summary>
    public enum DialogueNodeType
    {
        /// <summary>Somebody says something. The player continues.</summary>
        Line = 0,

        /// <summary>The player picks one of several answers.</summary>
        Choice = 1,

        /// <summary>Decides where to go from the conditions. Nothing is shown.</summary>
        Branch = 2,

        /// <summary>Runs its actions and goes on. Nothing is shown.</summary>
        Action = 3,

        /// <summary>Runs its actions and ends the dialogue.</summary>
        End = 4
    }

    /// <summary>What a condition checks.</summary>
    public enum DialogueConditionKind
    {
        /// <summary>The player has at least Count of the item in Key.</summary>
        HasItem = 0,

        /// <summary>The quest in Key has not been started.</summary>
        QuestNotStarted = 1,

        /// <summary>The quest in Key is in progress.</summary>
        QuestActive = 2,

        /// <summary>The quest in Key is in progress and every required objective is done: it can be handed in.</summary>
        QuestReady = 3,

        /// <summary>The quest in Key is finished.</summary>
        QuestCompleted = 4,

        /// <summary>The objective Second Key of the quest in Key is done.</summary>
        ObjectiveDone = 5,

        /// <summary>The flag in Key is set.</summary>
        FlagSet = 6,

        /// <summary>The flag in Key is not set.</summary>
        FlagNotSet = 7
    }

    /// <summary>What an action does.</summary>
    public enum DialogueActionKind
    {
        /// <summary>Gives Count of the item in Key to the player.</summary>
        GiveItem = 0,

        /// <summary>Takes Count of the item in Key from the player.</summary>
        TakeItem = 1,

        /// <summary>Starts the quest in Key.</summary>
        StartQuest = 2,

        /// <summary>Finishes the quest in Key and gives its rewards, even if objectives are missing.</summary>
        CompleteQuest = 3,

        /// <summary>Adds Count to the objective Second Key of the quest in Key.</summary>
        AdvanceObjective = 4,

        /// <summary>Sets the flag in Key.</summary>
        SetFlag = 5,

        /// <summary>Clears the flag in Key.</summary>
        ClearFlag = 6,

        /// <summary>Raises the game event in Key. Counter objectives with that target advance by one.</summary>
        RaiseEvent = 7
    }

    /// <summary>A check on the state of the game, used by branches and choices.</summary>
    [Serializable]
    public sealed class DialogueCondition
    {
        [SerializeField] private DialogueConditionKind _kind;
        [Tooltip("An item id, a quest id or a flag name, depending on the kind.")]
        [SerializeField] private string _key = string.Empty;
        [Tooltip("The objective id, for the Objective Done kind.")]
        [SerializeField] private string _secondKey = string.Empty;
        [SerializeField, Min(1)] private int _count = 1;

        public DialogueCondition()
        {
        }

        public DialogueCondition(DialogueConditionKind kind, string key, string secondKey = "", int count = 1)
        {
            _kind = kind;
            _key = key ?? string.Empty;
            _secondKey = secondKey ?? string.Empty;
            _count = Mathf.Max(1, count);
        }

        public DialogueConditionKind Kind => _kind;

        public string Key => _key;

        public string SecondKey => _secondKey;

        public int Count => _count;
    }

    /// <summary>Something that happens in the game when the dialogue reaches a node or the player picks an answer.</summary>
    [Serializable]
    public sealed class DialogueAction
    {
        [SerializeField] private DialogueActionKind _kind;
        [Tooltip("An item id, a quest id, a flag name or an event name, depending on the kind.")]
        [SerializeField] private string _key = string.Empty;
        [Tooltip("The objective id, for the Advance Objective kind.")]
        [SerializeField] private string _secondKey = string.Empty;
        [SerializeField, Min(1)] private int _count = 1;

        public DialogueAction()
        {
        }

        public DialogueAction(DialogueActionKind kind, string key, string secondKey = "", int count = 1)
        {
            _kind = kind;
            _key = key ?? string.Empty;
            _secondKey = secondKey ?? string.Empty;
            _count = Mathf.Max(1, count);
        }

        public DialogueActionKind Kind => _kind;

        public string Key => _key;

        public string SecondKey => _secondKey;

        public int Count => _count;
    }

    /// <summary>One answer of a choice node.</summary>
    [Serializable]
    public sealed class DialogueChoice
    {
        [SerializeField] private string _text = string.Empty;
        [Tooltip("The key of the translation in the localization table of the dialogue. Empty uses the text above.")]
        [SerializeField] private string _textKey = string.Empty;
        [Tooltip("The id of the node this answer leads to. Empty ends the dialogue.")]
        [SerializeField] private string _next = string.Empty;
        [Tooltip("The answer is only available when all of these hold.")]
        [SerializeField] private List<DialogueCondition> _conditions = new List<DialogueCondition>();
        [Tooltip("Hide the answer when it is not available. Off shows it greyed out.")]
        [SerializeField] private bool _hideWhenUnavailable = true;
        [SerializeField] private List<DialogueAction> _actions = new List<DialogueAction>();

        public DialogueChoice()
        {
        }

        public DialogueChoice(string text, string next)
        {
            _text = text ?? string.Empty;
            _next = next ?? string.Empty;
        }

        public string Text => _text;

        public string TextKey => _textKey;

        public string Next => _next;

        public IReadOnlyList<DialogueCondition> Conditions => _conditions;

        public bool HideWhenUnavailable => _hideWhenUnavailable;

        public IReadOnlyList<DialogueAction> Actions => _actions;

        public void SetNext(string next)
        {
            _next = next ?? string.Empty;
        }

        public void Configure(IEnumerable<DialogueCondition> conditions, IEnumerable<DialogueAction> actions, bool hideWhenUnavailable)
        {
            _conditions = conditions != null ? new List<DialogueCondition>(conditions) : new List<DialogueCondition>();
            _actions = actions != null ? new List<DialogueAction>(actions) : new List<DialogueAction>();
            _hideWhenUnavailable = hideWhenUnavailable;
        }
    }

    /// <summary>A step of a dialogue: a line, a choice, a branch, an action or the end.</summary>
    [Serializable]
    public sealed class DialogueNode
    {
        [Tooltip("A unique name inside this dialogue, such as 'greeting'. Other nodes point to it.")]
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private DialogueNodeType _type;
        [Tooltip("Who speaks. Shown above the text.")]
        [SerializeField] private string _speaker = string.Empty;
        [TextArea(2, 6)]
        [SerializeField] private string _text = string.Empty;
        [Tooltip("The key of the translation in the localization table of the dialogue. Empty uses the text above.")]
        [SerializeField] private string _textKey = string.Empty;
        [Tooltip("The id of the node that follows. For a Branch: where to go when the conditions hold. Empty ends the dialogue.")]
        [SerializeField] private string _next = string.Empty;
        [Tooltip("For a Branch: where to go when the conditions do not hold. Empty ends the dialogue.")]
        [SerializeField] private string _elseNext = string.Empty;
        [Tooltip("For a Branch: all of these must hold.")]
        [SerializeField] private List<DialogueCondition> _conditions = new List<DialogueCondition>();
        [Tooltip("Run when the dialogue reaches this node.")]
        [SerializeField] private List<DialogueAction> _actions = new List<DialogueAction>();
        [Tooltip("For a Choice: the answers.")]
        [SerializeField] private List<DialogueChoice> _choices = new List<DialogueChoice>();

        public DialogueNode()
        {
        }

        public DialogueNode(string id, DialogueNodeType type)
        {
            _id = id ?? string.Empty;
            _type = type;
        }

        public string Id => _id;

        public DialogueNodeType Type => _type;

        public string Speaker => _speaker;

        public string Text => _text;

        public string TextKey => _textKey;

        public string Next => _next;

        public string ElseNext => _elseNext;

        public IReadOnlyList<DialogueCondition> Conditions => _conditions;

        public IReadOnlyList<DialogueAction> Actions => _actions;

        public IReadOnlyList<DialogueChoice> Choices => _choices;

        /// <summary>Fills the node from code (tests and editor tools). Pass null for anything that does not apply.</summary>
        public DialogueNode Configure(
            string speaker,
            string text,
            string next,
            string elseNext = null,
            IEnumerable<DialogueCondition> conditions = null,
            IEnumerable<DialogueAction> actions = null,
            IEnumerable<DialogueChoice> choices = null)
        {
            _speaker = speaker ?? string.Empty;
            _text = text ?? string.Empty;
            _next = next ?? string.Empty;
            _elseNext = elseNext ?? string.Empty;
            _conditions = conditions != null ? new List<DialogueCondition>(conditions) : new List<DialogueCondition>();
            _actions = actions != null ? new List<DialogueAction>(actions) : new List<DialogueAction>();
            _choices = choices != null ? new List<DialogueChoice>(choices) : new List<DialogueChoice>();
            return this;
        }

        public void SetTextKey(string key)
        {
            _textKey = key ?? string.Empty;
        }
    }
}
