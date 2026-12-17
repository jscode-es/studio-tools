using System.Collections.Generic;
using Studio.Runtime.Dialogue;
using UnityEngine;

namespace Studio.Editor.Modules.Dialogue.Tests
{
    /// <summary>Builds dialogues and quests for the tests and cleans them up.</summary>
    internal sealed class TestData
    {
        private readonly List<Object> _created = new List<Object>();

        public DialogueGraph Graph(string id, params DialogueNode[] nodes)
        {
            var graph = ScriptableObject.CreateInstance<DialogueGraph>();
            graph.Configure(id, id, nodes.Length > 0 ? nodes[0].Id : string.Empty, nodes);
            _created.Add(graph);
            return graph;
        }

        public QuestDefinition Quest(string id, bool autoComplete, params QuestObjective[] objectives)
        {
            var quest = ScriptableObject.CreateInstance<QuestDefinition>();
            quest.Configure(id, id, string.Empty, autoComplete, objectives);
            _created.Add(quest);
            return quest;
        }

        public QuestDefinition QuestWithRewards(string id, QuestReward[] rewards, params QuestObjective[] objectives)
        {
            var quest = ScriptableObject.CreateInstance<QuestDefinition>();
            quest.Configure(id, id, string.Empty, true, objectives, rewards);
            _created.Add(quest);
            return quest;
        }

        public QuestLog Log(params QuestDefinition[] quests)
        {
            var byId = new Dictionary<string, QuestDefinition>();
            for (var i = 0; i < quests.Length; i++)
            {
                byId[quests[i].Id] = quests[i];
            }

            return new QuestLog(id => id != null && byId.TryGetValue(id, out var quest) ? quest : null);
        }

        public void Dispose()
        {
            for (var i = 0; i < _created.Count; i++)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
        }

        public static DialogueNode Line(string id, string text, string next, string speaker = "", IEnumerable<DialogueAction> actions = null)
        {
            return new DialogueNode(id, DialogueNodeType.Line).Configure(speaker, text, next, null, null, actions);
        }

        public static DialogueNode End(string id, IEnumerable<DialogueAction> actions = null)
        {
            return new DialogueNode(id, DialogueNodeType.End).Configure(string.Empty, string.Empty, string.Empty, null, null, actions);
        }

        public static DialogueNode Branch(string id, string whenTrue, string whenFalse, params DialogueCondition[] conditions)
        {
            return new DialogueNode(id, DialogueNodeType.Branch).Configure(string.Empty, string.Empty, whenTrue, whenFalse, conditions);
        }

        public static DialogueNode Act(string id, string next, params DialogueAction[] actions)
        {
            return new DialogueNode(id, DialogueNodeType.Action).Configure(string.Empty, string.Empty, next, null, null, actions);
        }

        public static DialogueNode Choice(string id, string text, params DialogueChoice[] choices)
        {
            return new DialogueNode(id, DialogueNodeType.Choice).Configure(string.Empty, text, string.Empty, null, null, null, choices);
        }

        public static DialogueChoice Answer(string text, string next, bool hideWhenUnavailable = true, DialogueCondition[] conditions = null, DialogueAction[] actions = null)
        {
            var choice = new DialogueChoice(text, next);
            choice.Configure(conditions, actions, hideWhenUnavailable);
            return choice;
        }
    }
}
