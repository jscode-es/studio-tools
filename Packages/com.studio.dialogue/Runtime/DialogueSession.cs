using System;
using System.Collections.Generic;

namespace Studio.Runtime.Dialogue
{
    /// <summary>What a running dialogue needs from the game: to check conditions, to run actions and to turn keys into text.</summary>
    public interface IDialogueContext
    {
        bool Evaluate(DialogueCondition condition);

        void Execute(DialogueAction action);

        /// <summary>The text to show for a node or an answer. <paramref name="table"/> and <paramref name="key"/> may be empty.</summary>
        string Text(string table, string key, string fallback);
    }

    public enum DialogueStepKind
    {
        Line = 0,
        Choice = 1
    }

    /// <summary>An answer as the player sees it.</summary>
    public readonly struct DialogueChoiceView
    {
        public DialogueChoiceView(int index, string text, bool enabled)
        {
            Index = index;
            Text = text;
            Enabled = enabled;
        }

        /// <summary>Position in the node, which is not the position on screen when answers are hidden.</summary>
        public int Index { get; }

        public string Text { get; }

        public bool Enabled { get; }
    }

    /// <summary>What the player is shown now.</summary>
    public sealed class DialogueStep
    {
        public DialogueStep(DialogueStepKind kind, string nodeId, string speaker, string text, bool hasNext, IReadOnlyList<DialogueChoiceView> choices)
        {
            Kind = kind;
            NodeId = nodeId;
            Speaker = speaker ?? string.Empty;
            Text = text ?? string.Empty;
            HasNext = hasNext;
            Choices = choices ?? new List<DialogueChoiceView>();
        }

        public DialogueStepKind Kind { get; }

        public string NodeId { get; }

        public string Speaker { get; }

        public string Text { get; }

        /// <summary>For a line: false when the dialogue ends after it, so the button can say "Close" instead of "Next".</summary>
        public bool HasNext { get; }

        public IReadOnlyList<DialogueChoiceView> Choices { get; }
    }

    /// <summary>
    /// Walks a dialogue. It follows branches and actions by itself and stops at the next thing the player has to see: a
    /// line or a choice. It does not know about screens, inventories or quests: the game gives it an
    /// <see cref="IDialogueContext"/>.
    /// </summary>
    public sealed class DialogueSession
    {
        /// <summary>Furthest the session follows branches and actions without showing anything. A dialogue that loops in silence ends here.</summary>
        public const int MaxSilentSteps = 200;

        private readonly DialogueGraph _graph;
        private readonly IDialogueContext _context;
        private DialogueNode _node;

        public DialogueSession(DialogueGraph graph, IDialogueContext context)
        {
            _graph = graph;
            _context = context;
        }

        public bool IsRunning { get; private set; }

        /// <summary>What is on screen. Null when nothing is.</summary>
        public DialogueStep Current { get; private set; }

        /// <summary>Why the dialogue ended abnormally (a missing node, a silent loop). Null when it ended normally.</summary>
        public string Problem { get; private set; }

        public event Action<DialogueStep> StepChanged;

        public event Action Ended;

        public void Start()
        {
            if (IsRunning)
            {
                return;
            }

            IsRunning = true;
            Problem = null;
            Current = null;
            if (_graph == null || _context == null)
            {
                Finish("There is no dialogue to run.");
                return;
            }

            Go(_graph.StartNodeId);
        }

        /// <summary>Continues after a line.</summary>
        public void Advance()
        {
            if (!IsRunning || _node == null || Current == null || Current.Kind != DialogueStepKind.Line)
            {
                return;
            }

            Go(_node.Next);
        }

        /// <summary>Picks an answer by its position in <see cref="DialogueStep.Choices"/>.</summary>
        public void Choose(int position)
        {
            if (!IsRunning || _node == null || Current == null || Current.Kind != DialogueStepKind.Choice)
            {
                return;
            }

            if (position < 0 || position >= Current.Choices.Count || !Current.Choices[position].Enabled)
            {
                return;
            }

            var choice = _node.Choices[Current.Choices[position].Index];
            RunActions(choice.Actions);
            Go(choice.Next);
        }

        public void Cancel()
        {
            if (IsRunning)
            {
                Finish(null);
            }
        }

        private void Go(string nodeId)
        {
            var id = nodeId;
            for (var guard = 0; guard < MaxSilentSteps; guard++)
            {
                if (string.IsNullOrEmpty(id))
                {
                    Finish(null);
                    return;
                }

                if (!_graph.TryGetNode(id, out var node))
                {
                    Finish("The dialogue points to a node that does not exist: '" + id + "'.");
                    return;
                }

                _node = node;
                switch (node.Type)
                {
                    case DialogueNodeType.Line:
                        RunActions(node.Actions);
                        Show(new DialogueStep(
                            DialogueStepKind.Line,
                            node.Id,
                            node.Speaker,
                            _context.Text(_graph.LocalizationTable, node.TextKey, node.Text),
                            !string.IsNullOrEmpty(node.Next),
                            null));
                        return;

                    case DialogueNodeType.Choice:
                        RunActions(node.Actions);
                        var views = BuildChoices(node);
                        if (views.Count == 0)
                        {
                            Finish(node.Choices.Count == 0
                                ? "The choice '" + node.Id + "' has no answers."
                                : "No answer of the choice '" + node.Id + "' is available.");
                            return;
                        }

                        Show(new DialogueStep(
                            DialogueStepKind.Choice,
                            node.Id,
                            node.Speaker,
                            _context.Text(_graph.LocalizationTable, node.TextKey, node.Text),
                            false,
                            views));
                        return;

                    case DialogueNodeType.Branch:
                        id = AllHold(node.Conditions) ? node.Next : node.ElseNext;
                        break;

                    case DialogueNodeType.Action:
                        RunActions(node.Actions);
                        id = node.Next;
                        break;

                    default:
                        RunActions(node.Actions);
                        Finish(null);
                        return;
                }
            }

            Finish("The dialogue went round more than " + MaxSilentSteps + " nodes without showing anything. Does a branch loop on itself?");
        }

        private List<DialogueChoiceView> BuildChoices(DialogueNode node)
        {
            var views = new List<DialogueChoiceView>();
            for (var i = 0; i < node.Choices.Count; i++)
            {
                var choice = node.Choices[i];
                var available = AllHold(choice.Conditions);
                if (!available && choice.HideWhenUnavailable)
                {
                    continue;
                }

                views.Add(new DialogueChoiceView(i, _context.Text(_graph.LocalizationTable, choice.TextKey, choice.Text), available));
            }

            return views;
        }

        private bool AllHold(IReadOnlyList<DialogueCondition> conditions)
        {
            for (var i = 0; i < conditions.Count; i++)
            {
                if (conditions[i] != null && !_context.Evaluate(conditions[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private void RunActions(IReadOnlyList<DialogueAction> actions)
        {
            for (var i = 0; i < actions.Count; i++)
            {
                if (actions[i] != null)
                {
                    _context.Execute(actions[i]);
                }
            }
        }

        private void Show(DialogueStep step)
        {
            Current = step;
            StepChanged?.Invoke(step);
        }

        private void Finish(string problem)
        {
            IsRunning = false;
            Problem = problem;
            Current = null;
            _node = null;
            Ended?.Invoke();
        }
    }
}
