using UnityEngine;

namespace Studio.Runtime.Dialogue
{
    /// <summary>
    /// Connects a dialogue to the game: the <see cref="QuestManager"/> for quests and flags, and
    /// <see cref="DialogueServices"/> for items and translations. A missing piece never throws: a condition on it is false
    /// and an action on it is skipped with a warning.
    /// </summary>
    public sealed class DefaultDialogueContext : IDialogueContext
    {
        public bool Evaluate(DialogueCondition condition)
        {
            if (condition == null)
            {
                return true;
            }

            var manager = QuestManager.Main;
            switch (condition.Kind)
            {
                case DialogueConditionKind.HasItem:
                    return DialogueServices.Items != null && DialogueServices.Items.CountOf(condition.Key) >= condition.Count;

                case DialogueConditionKind.QuestNotStarted:
                    return manager == null || manager.Log.GetState(condition.Key) == QuestState.NotStarted;

                case DialogueConditionKind.QuestActive:
                    return manager != null && manager.Log.GetState(condition.Key) == QuestState.Active;

                case DialogueConditionKind.QuestReady:
                    return manager != null && manager.Log.IsReady(condition.Key);

                case DialogueConditionKind.QuestCompleted:
                    return manager != null && manager.Log.GetState(condition.Key) == QuestState.Completed;

                case DialogueConditionKind.ObjectiveDone:
                    return manager != null && manager.Log.IsObjectiveDone(condition.Key, condition.SecondKey);

                case DialogueConditionKind.FlagSet:
                    return manager != null && manager.Log.HasFlag(condition.Key);

                case DialogueConditionKind.FlagNotSet:
                    return manager == null || !manager.Log.HasFlag(condition.Key);

                default:
                    return false;
            }
        }

        public void Execute(DialogueAction action)
        {
            if (action == null)
            {
                return;
            }

            var manager = QuestManager.Main;
            switch (action.Kind)
            {
                case DialogueActionKind.GiveItem:
                    if (RequireItems(action))
                    {
                        DialogueServices.Items.Add(action.Key, action.Count);
                    }

                    break;

                case DialogueActionKind.TakeItem:
                    if (RequireItems(action))
                    {
                        DialogueServices.Items.Remove(action.Key, action.Count);
                    }

                    break;

                case DialogueActionKind.StartQuest:
                    if (RequireManager(manager, action))
                    {
                        manager.StartQuest(action.Key);
                    }

                    break;

                case DialogueActionKind.CompleteQuest:
                    if (RequireManager(manager, action))
                    {
                        manager.CompleteQuest(action.Key, true);
                    }

                    break;

                case DialogueActionKind.AdvanceObjective:
                    if (RequireManager(manager, action))
                    {
                        manager.AdvanceObjective(action.Key, action.SecondKey, action.Count);
                    }

                    break;

                case DialogueActionKind.SetFlag:
                    if (RequireManager(manager, action))
                    {
                        manager.Log.SetFlag(action.Key);
                    }

                    break;

                case DialogueActionKind.ClearFlag:
                    if (RequireManager(manager, action))
                    {
                        manager.Log.ClearFlag(action.Key);
                    }

                    break;

                case DialogueActionKind.RaiseEvent:
                    DialogueEvents.Raise(action.Key);
                    if (manager != null)
                    {
                        manager.Report(action.Key);
                    }

                    break;
            }
        }

        public string Text(string table, string key, string fallback)
        {
            var resolver = DialogueServices.Text;
            if (resolver == null || string.IsNullOrEmpty(table) || string.IsNullOrEmpty(key))
            {
                return fallback ?? string.Empty;
            }

            return resolver.Resolve(table, key, fallback) ?? string.Empty;
        }

        private static bool RequireItems(DialogueAction action)
        {
            if (DialogueServices.Items != null)
            {
                return true;
            }

            Debug.LogWarning("Dialogue action " + action.Kind + " '" + action.Key + "' skipped: there is no inventory integration.");
            return false;
        }

        private static bool RequireManager(QuestManager manager, DialogueAction action)
        {
            if (manager != null)
            {
                return true;
            }

            Debug.LogWarning("Dialogue action " + action.Kind + " '" + action.Key + "' skipped: there is no Quest Manager in the scene.");
            return false;
        }
    }
}
