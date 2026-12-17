#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Text;
using Studio.Runtime.Diagnostics;
using UnityEngine.Scripting;

namespace Studio.Runtime.Save.DebugCommands
{
    /// <summary>
    /// Save System commands for the Debug Console (only present when the Studio Debug Console package is installed, and
    /// only in the Editor and development builds).
    /// </summary>
    internal static class SaveCommands
    {
        private const string QuickSlot = "quick";

        [Preserve]
        [StudioCommand("save", Description = "Saves the game to a slot (default 'quick').")]
        private static string Save(string slot = QuickSlot)
        {
            return StudioSave.Save(slot, "Debug console").Message;
        }

        [Preserve]
        [StudioCommand("load", Description = "Loads a slot (default 'quick').")]
        private static string Load(string slot = QuickSlot)
        {
            return StudioSave.Load(slot).Message;
        }

        [Preserve]
        [StudioCommand("wipe", Description = "Deletes a slot, or every slot with 'wipe all'.")]
        private static string Wipe(string slot = QuickSlot)
        {
            if (slot == "all")
            {
                var count = 0;
                foreach (var info in StudioSave.ListSlots())
                {
                    if (StudioSave.Delete(info.Id))
                    {
                        count++;
                    }
                }

                return $"Deleted {count} slot(s).";
            }

            return StudioSave.Delete(slot) ? $"Deleted '{slot}'." : $"There is no slot '{slot}'.";
        }

        [Preserve]
        [StudioCommand("slots", Description = "Lists the save slots.")]
        private static string Slots()
        {
            var slots = StudioSave.ListSlots();
            if (slots.Count == 0)
            {
                return "There are no saves. Folder: " + StudioSave.Folder;
            }

            var builder = new StringBuilder();
            foreach (var info in slots)
            {
                builder.Append(info.Id).Append("  ").Append(info.Status);
                if (info.SavedAtUtc.HasValue)
                {
                    builder.Append("  ").Append(info.SavedAtUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture));
                }

                builder.Append('\n');
            }

            return builder.ToString().TrimEnd();
        }
    }
}
#endif
