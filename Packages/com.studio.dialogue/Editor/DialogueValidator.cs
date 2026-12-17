using System.Collections.Generic;
using Studio.Runtime.Dialogue;

namespace Studio.Editor.Modules.Dialogue
{
    /// <summary>
    /// Finds problems in dialogues and quests before the player does: dead links, nodes that are never reached, a dialogue
    /// that can never end, ids that do not exist, duplicated ids. It works on the assets only, so it can run in tests and
    /// before a build.
    /// </summary>
    public static class DialogueValidator
    {
        /// <param name="graphs">Every dialogue in the project.</param>
        /// <param name="quests">Every quest in the project.</param>
        /// <param name="knownItemIds">The ids of the items that exist, or null when there is no item database to compare with.</param>
        public static DialogueReport Analyze(IReadOnlyList<DialogueGraph> graphs, IReadOnlyList<QuestDefinition> quests, ISet<string> knownItemIds)
        {
            graphs = graphs ?? new List<DialogueGraph>();
            quests = quests ?? new List<QuestDefinition>();
            var report = new DialogueReport(graphs.Count, quests.Count);

            var questById = new Dictionary<string, QuestDefinition>();
            for (var i = 0; i < quests.Count; i++)
            {
                var quest = quests[i];
                if (quest == null)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(quest.Id) && !questById.ContainsKey(quest.Id))
                {
                    questById[quest.Id] = quest;
                }
                else if (!string.IsNullOrEmpty(quest.Id))
                {
                    report.Add(DialogueSeverity.Error, quest, string.Empty, "The quest id '" + quest.Id + "' is used by another quest too.");
                }
            }

            for (var i = 0; i < quests.Count; i++)
            {
                if (quests[i] != null)
                {
                    AnalyzeQuest(quests[i], knownItemIds, report);
                }
            }

            var graphIds = new HashSet<string>();
            for (var i = 0; i < graphs.Count; i++)
            {
                var graph = graphs[i];
                if (graph == null)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(graph.Id) && !graphIds.Add(graph.Id))
                {
                    report.Add(DialogueSeverity.Error, graph, string.Empty, "The dialogue id '" + graph.Id + "' is used by another dialogue too.");
                }

                AnalyzeGraph(graph, questById, knownItemIds, report);
            }

            return report;
        }

        public static DialogueReport AnalyzeOne(DialogueGraph graph, IReadOnlyList<QuestDefinition> quests, ISet<string> knownItemIds)
        {
            var report = new DialogueReport(graph != null ? 1 : 0, 0);
            if (graph == null)
            {
                return report;
            }

            var questById = new Dictionary<string, QuestDefinition>();
            if (quests != null)
            {
                for (var i = 0; i < quests.Count; i++)
                {
                    if (quests[i] != null && !string.IsNullOrEmpty(quests[i].Id) && !questById.ContainsKey(quests[i].Id))
                    {
                        questById[quests[i].Id] = quests[i];
                    }
                }
            }

            AnalyzeGraph(graph, questById, knownItemIds, report);
            return report;
        }

        public static DialogueReport AnalyzeOne(QuestDefinition quest, ISet<string> knownItemIds)
        {
            var report = new DialogueReport(0, quest != null ? 1 : 0);
            if (quest != null)
            {
                AnalyzeQuest(quest, knownItemIds, report);
            }

            return report;
        }

        // ---------- Quests ----------

        private static void AnalyzeQuest(QuestDefinition quest, ISet<string> knownItemIds, DialogueReport report)
        {
            if (string.IsNullOrEmpty(quest.Id))
            {
                report.Add(DialogueSeverity.Error, quest, string.Empty, "The quest has no id, so nothing can start it.");
            }
            else if (!DialogueIdRules.IsValid(quest.Id))
            {
                report.Add(DialogueSeverity.Error, quest, string.Empty, "The id '" + quest.Id + "' cannot be typed: use lower case letters, digits, '.', '-' and '_'.");
            }

            var objectives = quest.Objectives;
            if (objectives.Count == 0)
            {
                report.Add(DialogueSeverity.Warning, quest, string.Empty, quest.AutoComplete
                    ? "It has no objectives, so it finishes the moment it starts."
                    : "It has no objectives. It can only be finished by a dialogue or from code.");
            }

            var seen = new HashSet<string>();
            var required = 0;
            for (var i = 0; i < objectives.Count; i++)
            {
                var objective = objectives[i];
                var place = "objective " + (i + 1);
                if (objective == null)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(objective.Id))
                {
                    report.Add(DialogueSeverity.Error, quest, place, "The objective has no id.");
                }
                else
                {
                    place = "objective '" + objective.Id + "'";
                    if (!seen.Add(objective.Id))
                    {
                        report.Add(DialogueSeverity.Error, quest, place, "Another objective has the same id.");
                    }
                    else if (!DialogueIdRules.IsValid(objective.Id))
                    {
                        report.Add(DialogueSeverity.Error, quest, place, "The id cannot be typed: use lower case letters, digits, '.', '-' and '_'.");
                    }
                }

                if (!objective.Optional)
                {
                    required++;
                }

                if (objective.Kind != QuestObjectiveKind.Manual && string.IsNullOrEmpty(objective.Target))
                {
                    report.Add(DialogueSeverity.Error, quest, place, objective.Kind == QuestObjectiveKind.Collect
                        ? "A Collect objective needs the id of the item in Target."
                        : "A Counter objective needs the name of the event in Target.");
                }

                if (objective.Kind == QuestObjectiveKind.Collect && !string.IsNullOrEmpty(objective.Target)
                    && knownItemIds != null && !knownItemIds.Contains(objective.Target))
                {
                    report.Add(DialogueSeverity.Warning, quest, place, "There is no item '" + objective.Target + "' in the item database.");
                }
            }

            if (objectives.Count > 0 && required == 0)
            {
                report.Add(DialogueSeverity.Warning, quest, string.Empty, "Every objective is optional, so the quest is ready as soon as it starts.");
            }

            for (var i = 0; i < quest.Rewards.Count; i++)
            {
                var reward = quest.Rewards[i];
                if (reward == null)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(reward.ItemId))
                {
                    report.Add(DialogueSeverity.Error, quest, "reward " + (i + 1), "The reward has no item id.");
                }
                else if (knownItemIds != null && !knownItemIds.Contains(reward.ItemId))
                {
                    report.Add(DialogueSeverity.Warning, quest, "reward '" + reward.ItemId + "'", "There is no item '" + reward.ItemId + "' in the item database.");
                }
            }
        }

        // ---------- Dialogues ----------

        private sealed class GraphContext
        {
            public DialogueGraph Graph;
            public Dictionary<string, DialogueNode> Nodes;
            public Dictionary<string, QuestDefinition> Quests;
            public ISet<string> Items;
            public DialogueReport Report;
        }

        private static void AnalyzeGraph(DialogueGraph graph, Dictionary<string, QuestDefinition> quests, ISet<string> knownItemIds, DialogueReport report)
        {
            if (string.IsNullOrEmpty(graph.Id))
            {
                report.Add(DialogueSeverity.Error, graph, string.Empty, "The dialogue has no id, so it cannot be started by id.");
            }
            else if (!DialogueIdRules.IsValid(graph.Id))
            {
                report.Add(DialogueSeverity.Error, graph, string.Empty, "The id '" + graph.Id + "' cannot be typed: use lower case letters, digits, '.', '-' and '_'.");
            }

            if (graph.Nodes.Count == 0)
            {
                report.Add(DialogueSeverity.Error, graph, string.Empty, "The dialogue has no nodes.");
                return;
            }

            var context = new GraphContext
            {
                Graph = graph,
                Nodes = new Dictionary<string, DialogueNode>(),
                Quests = quests,
                Items = knownItemIds,
                Report = report
            };

            for (var i = 0; i < graph.Nodes.Count; i++)
            {
                var node = graph.Nodes[i];
                if (node == null)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(node.Id))
                {
                    report.Add(DialogueSeverity.Error, graph, "node " + (i + 1), "The node has no id, so nothing can lead to it.");
                }
                else if (context.Nodes.ContainsKey(node.Id))
                {
                    report.Add(DialogueSeverity.Error, graph, "node '" + node.Id + "'", "Another node has the same id.");
                }
                else
                {
                    context.Nodes[node.Id] = node;
                }
            }

            if (string.IsNullOrEmpty(graph.StartNodeId))
            {
                report.Add(DialogueSeverity.Error, graph, string.Empty, "There is no start node.");
            }
            else if (!context.Nodes.ContainsKey(graph.StartNodeId))
            {
                report.Add(DialogueSeverity.Error, graph, string.Empty, "The start node '" + graph.StartNodeId + "' does not exist.");
            }

            var keyWithoutTable = false;
            foreach (var pair in context.Nodes)
            {
                var node = pair.Value;
                var place = "node '" + node.Id + "'";
                CheckNode(context, node, place);
                if (string.IsNullOrEmpty(graph.LocalizationTable) && HasTextKey(node))
                {
                    keyWithoutTable = true;
                }
            }

            if (keyWithoutTable)
            {
                report.Add(DialogueSeverity.Warning, graph, string.Empty, "Some texts have a key, but the dialogue has no Localization Table, so the keys are ignored.");
            }

            CheckReachability(context);
            CheckSilentLoops(context);
        }

        private static bool HasTextKey(DialogueNode node)
        {
            if (!string.IsNullOrEmpty(node.TextKey))
            {
                return true;
            }

            for (var i = 0; i < node.Choices.Count; i++)
            {
                if (node.Choices[i] != null && !string.IsNullOrEmpty(node.Choices[i].TextKey))
                {
                    return true;
                }
            }

            return false;
        }

        private static void CheckNode(GraphContext context, DialogueNode node, string place)
        {
            var report = context.Report;
            var graph = context.Graph;

            switch (node.Type)
            {
                case DialogueNodeType.Line:
                    if (string.IsNullOrEmpty(node.Text) && string.IsNullOrEmpty(node.TextKey))
                    {
                        report.Add(DialogueSeverity.Warning, graph, place, "The line says nothing.");
                    }

                    CheckLink(context, node.Next, place, "Next");
                    break;

                case DialogueNodeType.Choice:
                    if (node.Choices.Count == 0)
                    {
                        report.Add(DialogueSeverity.Error, graph, place, "The choice has no answers.");
                    }

                    for (var i = 0; i < node.Choices.Count; i++)
                    {
                        var choice = node.Choices[i];
                        if (choice == null)
                        {
                            continue;
                        }

                        var choicePlace = place + ", answer " + (i + 1);
                        if (string.IsNullOrEmpty(choice.Text) && string.IsNullOrEmpty(choice.TextKey))
                        {
                            report.Add(DialogueSeverity.Warning, graph, choicePlace, "The answer has no text.");
                        }

                        CheckLink(context, choice.Next, choicePlace, "Next");
                        CheckConditions(context, choice.Conditions, choicePlace);
                        CheckActions(context, choice.Actions, choicePlace);
                    }

                    break;

                case DialogueNodeType.Branch:
                    if (node.Conditions.Count == 0)
                    {
                        report.Add(DialogueSeverity.Warning, graph, place, "The branch has no conditions, so it always goes to Next.");
                    }

                    CheckLink(context, node.Next, place, "Next");
                    CheckLink(context, node.ElseNext, place, "Else Next");
                    break;

                case DialogueNodeType.Action:
                    if (node.Actions.Count == 0)
                    {
                        report.Add(DialogueSeverity.Warning, graph, place, "The action node has no actions.");
                    }

                    CheckLink(context, node.Next, place, "Next");
                    break;
            }

            CheckConditions(context, node.Conditions, place);
            CheckActions(context, node.Actions, place);
        }

        private static void CheckLink(GraphContext context, string target, string place, string field)
        {
            if (!string.IsNullOrEmpty(target) && !context.Nodes.ContainsKey(target))
            {
                context.Report.Add(DialogueSeverity.Error, context.Graph, place, field + " points to '" + target + "', which does not exist.");
            }
        }

        private static void CheckConditions(GraphContext context, IReadOnlyList<DialogueCondition> conditions, string place)
        {
            for (var i = 0; i < conditions.Count; i++)
            {
                var condition = conditions[i];
                if (condition == null)
                {
                    continue;
                }

                switch (condition.Kind)
                {
                    case DialogueConditionKind.HasItem:
                        CheckItem(context, condition.Key, place, "condition");
                        break;
                    case DialogueConditionKind.ObjectiveDone:
                        CheckObjective(context, condition.Key, condition.SecondKey, place, "condition");
                        break;
                    case DialogueConditionKind.FlagSet:
                    case DialogueConditionKind.FlagNotSet:
                        CheckName(context, condition.Key, place, "The flag condition has no flag name.");
                        break;
                    default:
                        CheckQuest(context, condition.Key, place, "condition");
                        break;
                }
            }
        }

        private static void CheckActions(GraphContext context, IReadOnlyList<DialogueAction> actions, string place)
        {
            for (var i = 0; i < actions.Count; i++)
            {
                var action = actions[i];
                if (action == null)
                {
                    continue;
                }

                switch (action.Kind)
                {
                    case DialogueActionKind.GiveItem:
                    case DialogueActionKind.TakeItem:
                        CheckItem(context, action.Key, place, "action");
                        break;
                    case DialogueActionKind.StartQuest:
                    case DialogueActionKind.CompleteQuest:
                        CheckQuest(context, action.Key, place, "action");
                        break;
                    case DialogueActionKind.AdvanceObjective:
                        CheckObjective(context, action.Key, action.SecondKey, place, "action");
                        break;
                    case DialogueActionKind.SetFlag:
                    case DialogueActionKind.ClearFlag:
                        CheckName(context, action.Key, place, "The flag action has no flag name.");
                        break;
                    case DialogueActionKind.RaiseEvent:
                        CheckName(context, action.Key, place, "The Raise Event action has no event name.");
                        break;
                }
            }
        }

        private static void CheckName(GraphContext context, string name, string place, string message)
        {
            if (string.IsNullOrEmpty(name))
            {
                context.Report.Add(DialogueSeverity.Error, context.Graph, place, message);
            }
        }

        private static void CheckItem(GraphContext context, string itemId, string place, string what)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                context.Report.Add(DialogueSeverity.Error, context.Graph, place, "An item " + what + " has no item id.");
            }
            else if (context.Items != null && !context.Items.Contains(itemId))
            {
                context.Report.Add(DialogueSeverity.Warning, context.Graph, place, "There is no item '" + itemId + "' in the item database.");
            }
        }

        private static void CheckQuest(GraphContext context, string questId, string place, string what)
        {
            if (string.IsNullOrEmpty(questId))
            {
                context.Report.Add(DialogueSeverity.Error, context.Graph, place, "A quest " + what + " has no quest id.");
            }
            else if (!context.Quests.ContainsKey(questId))
            {
                context.Report.Add(DialogueSeverity.Error, context.Graph, place, "There is no quest '" + questId + "'.");
            }
        }

        private static void CheckObjective(GraphContext context, string questId, string objectiveId, string place, string what)
        {
            if (string.IsNullOrEmpty(questId) || string.IsNullOrEmpty(objectiveId))
            {
                context.Report.Add(DialogueSeverity.Error, context.Graph, place, "An objective " + what + " needs a quest id and an objective id.");
                return;
            }

            if (!context.Quests.TryGetValue(questId, out var quest))
            {
                context.Report.Add(DialogueSeverity.Error, context.Graph, place, "There is no quest '" + questId + "'.");
            }
            else if (!quest.TryGetObjective(objectiveId, out _))
            {
                context.Report.Add(DialogueSeverity.Error, context.Graph, place, "The quest '" + questId + "' has no objective '" + objectiveId + "'.");
            }
        }

        // ---------- Flow ----------

        private static IEnumerable<string> Targets(DialogueNode node)
        {
            switch (node.Type)
            {
                case DialogueNodeType.Choice:
                    for (var i = 0; i < node.Choices.Count; i++)
                    {
                        if (node.Choices[i] != null)
                        {
                            yield return node.Choices[i].Next;
                        }
                    }

                    break;
                case DialogueNodeType.Branch:
                    yield return node.Next;
                    yield return node.ElseNext;
                    break;
                case DialogueNodeType.End:
                    break;
                default:
                    yield return node.Next;
                    break;
            }
        }

        private static void CheckReachability(GraphContext context)
        {
            if (string.IsNullOrEmpty(context.Graph.StartNodeId) || !context.Nodes.ContainsKey(context.Graph.StartNodeId))
            {
                return;
            }

            var reached = new HashSet<string>();
            var queue = new Queue<string>();
            queue.Enqueue(context.Graph.StartNodeId);
            reached.Add(context.Graph.StartNodeId);
            var canEnd = false;

            while (queue.Count > 0)
            {
                var node = context.Nodes[queue.Dequeue()];
                if (node.Type == DialogueNodeType.End)
                {
                    canEnd = true;
                }

                foreach (var target in Targets(node))
                {
                    if (string.IsNullOrEmpty(target))
                    {
                        canEnd = true;
                    }
                    else if (context.Nodes.ContainsKey(target) && reached.Add(target))
                    {
                        queue.Enqueue(target);
                    }
                }
            }

            foreach (var pair in context.Nodes)
            {
                if (!reached.Contains(pair.Key))
                {
                    context.Report.Add(DialogueSeverity.Warning, context.Graph, "node '" + pair.Key + "'", "Nothing leads to this node from the start, so it is never reached.");
                }
            }

            if (!canEnd)
            {
                context.Report.Add(DialogueSeverity.Error, context.Graph, string.Empty, "The dialogue can never end: every path goes round in circles. Add an End node or leave a Next empty.");
            }
        }

        private static bool IsSilent(DialogueNode node)
        {
            return node.Type == DialogueNodeType.Branch || node.Type == DialogueNodeType.Action;
        }

        private static void CheckSilentLoops(GraphContext context)
        {
            var state = new Dictionary<string, int>();
            var reported = false;
            foreach (var id in context.Nodes.Keys)
            {
                if (!reported && IsSilent(context.Nodes[id]) && Visit(context, id, state))
                {
                    context.Report.Add(DialogueSeverity.Error, context.Graph, "node '" + id + "'", "Branches and action nodes lead back to each other without showing anything, so the dialogue would get stuck.");
                    reported = true;
                }
            }
        }

        // Returns true when a cycle of silent nodes is reachable from the node. 1 = on the current path, 2 = done.
        private static bool Visit(GraphContext context, string id, Dictionary<string, int> state)
        {
            if (state.TryGetValue(id, out var current))
            {
                return current == 1;
            }

            state[id] = 1;
            var node = context.Nodes[id];
            foreach (var target in Targets(node))
            {
                if (!string.IsNullOrEmpty(target)
                    && context.Nodes.TryGetValue(target, out var next)
                    && IsSilent(next)
                    && Visit(context, target, state))
                {
                    return true;
                }
            }

            state[id] = 2;
            return false;
        }
    }
}
