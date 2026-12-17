#if UNITY_EDITOR || DEBUG
using System.Text;
using Studio.Runtime.Diagnostics;
using UnityEngine.Scripting;

namespace Studio.Runtime.Dialogue.DebugCommands
{
    /// <summary>
    /// Quest and dialogue commands for the Debug Console (only present when the Studio Debug Console package is
    /// installed, and only in the Editor and development builds). They act on the main Quest Manager and Dialogue Runner.
    /// </summary>
    internal static class DialogueCommands
    {
        [Preserve]
        [StudioCommand("quests", Description = "Lists the quests in progress and their objectives.")]
        private static string Quests()
        {
            if (!TryGetManager(out var manager, out var error))
            {
                return error;
            }

            var active = manager.Log.ActiveQuestIds;
            if (active.Count == 0)
            {
                return "No quest in progress.";
            }

            var builder = new StringBuilder();
            for (var i = 0; i < active.Count; i++)
            {
                var definition = manager.FindQuest(active[i]);
                builder.Append(active[i]).Append(manager.Log.IsReady(active[i]) ? "  (ready)" : string.Empty).Append('\n');
                if (definition == null)
                {
                    continue;
                }

                for (var j = 0; j < definition.Objectives.Count; j++)
                {
                    var objective = definition.Objectives[j];
                    builder.Append("  ").Append(objective.Id).Append(": ")
                        .Append(manager.Log.GetProgress(active[i], objective.Id)).Append('/').Append(objective.Required).Append('\n');
                }
            }

            return builder.ToString().TrimEnd();
        }

        [Preserve]
        [StudioCommand("quest-start", Description = "Starts a quest: quest-start <id>.")]
        private static string StartQuest(string id)
        {
            if (!TryGetManager(out var manager, out var error))
            {
                return error;
            }

            return manager.StartQuest(id)
                ? "Started '" + id + "'."
                : "Could not start '" + id + "': it does not exist, is in progress or is finished.";
        }

        [Preserve]
        [StudioCommand("quest-complete", Description = "Finishes a quest in progress and gives its rewards: quest-complete <id>.")]
        private static string CompleteQuest(string id)
        {
            if (!TryGetManager(out var manager, out var error))
            {
                return error;
            }

            return manager.CompleteQuest(id, true) ? "Completed '" + id + "'." : "'" + id + "' is not in progress.";
        }

        [Preserve]
        [StudioCommand("quest-fail", Description = "Fails a quest in progress: quest-fail <id>.")]
        private static string FailQuest(string id)
        {
            if (!TryGetManager(out var manager, out var error))
            {
                return error;
            }

            return manager.FailQuest(id) ? "Failed '" + id + "'." : "'" + id + "' is not in progress.";
        }

        [Preserve]
        [StudioCommand("quest-progress", Description = "Advances an objective: quest-progress <quest> <objective> [amount].")]
        private static string Progress(string quest, string objective, int amount = 1)
        {
            if (!TryGetManager(out var manager, out var error))
            {
                return error;
            }

            return manager.AdvanceObjective(quest, objective, amount)
                ? "Advanced '" + objective + "' of '" + quest + "' to " + manager.Log.GetProgress(quest, objective) + "."
                : "Nothing advanced: the quest is not in progress, the objective does not exist or it is already done.";
        }

        [Preserve]
        [StudioCommand("quest-event", Description = "Raises a game event for Counter objectives: quest-event <name> [amount].")]
        private static string RaiseEvent(string name, int amount = 1)
        {
            if (!TryGetManager(out var manager, out var error))
            {
                return error;
            }

            manager.Report(name, amount);
            DialogueEvents.Raise(name);
            return "Reported '" + name + "' x" + amount + ".";
        }

        [Preserve]
        [StudioCommand("flag", Description = "Shows, sets or clears a story flag: flag <name> [on|off].")]
        private static string Flag(string name, string state = "")
        {
            if (!TryGetManager(out var manager, out var error))
            {
                return error;
            }

            var requested = (state ?? string.Empty).Trim().ToLowerInvariant();
            if (requested == "on" || requested == "true" || requested == "1")
            {
                manager.Log.SetFlag(name);
            }
            else if (requested == "off" || requested == "false" || requested == "0")
            {
                manager.Log.ClearFlag(name);
            }

            return "Flag '" + name + "' is " + (manager.Log.HasFlag(name) ? "on." : "off.");
        }

        [Preserve]
        [StudioCommand("talk", Description = "Starts a dialogue by its id: talk <id>.")]
        private static string Talk(string id)
        {
            var runner = DialogueRunner.Main;
            if (runner == null)
            {
                return "There is no Dialogue Runner in the scene. Enter Play mode with one.";
            }

            if (runner.IsRunning)
            {
                return "A dialogue is already running.";
            }

            return runner.Play(id) ? "Playing '" + id + "'." : "There is no dialogue '" + id + "' in the database.";
        }

        private static bool TryGetManager(out QuestManager manager, out string error)
        {
            manager = QuestManager.Main;
            error = manager == null ? "There is no Quest Manager in the scene. Enter Play mode with one." : string.Empty;
            return manager != null;
        }
    }
}
#endif
