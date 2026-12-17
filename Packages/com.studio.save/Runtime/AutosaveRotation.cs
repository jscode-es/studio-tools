using System.Collections.Generic;

namespace Studio.Runtime.Save
{
    /// <summary>Which slot the next autosave goes to. With several autosave slots they are used in turn, oldest first.</summary>
    public static class AutosaveRotation
    {
        public const string BaseName = "autosave";

        public static string SlotName(int index, int count)
        {
            return count <= 1 ? BaseName : BaseName + "_" + index;
        }

        public static List<string> AllSlots(int count)
        {
            var slots = new List<string>();
            var total = count < 1 ? 1 : count;
            for (var i = 1; i <= total; i++)
            {
                slots.Add(SlotName(i, total));
            }

            return slots;
        }

        public static bool IsAutosaveSlot(string id)
        {
            return id != null && (id == BaseName || id.StartsWith(BaseName + "_", System.StringComparison.Ordinal));
        }

        /// <summary>The first autosave slot that is empty or damaged, or else the one saved the longest ago.</summary>
        public static string NextSlot(IReadOnlyList<SaveSlotInfo> existing, int count)
        {
            var slots = AllSlots(count);
            var byId = new Dictionary<string, SaveSlotInfo>();
            foreach (var info in existing)
            {
                byId[info.Id] = info;
            }

            string oldest = null;
            var oldestTime = System.DateTime.MaxValue;
            foreach (var slot in slots)
            {
                if (!byId.TryGetValue(slot, out var info) || info.Status != SaveSlotStatus.Ok || !info.SavedAtUtc.HasValue)
                {
                    return slot;
                }

                if (info.SavedAtUtc.Value < oldestTime)
                {
                    oldestTime = info.SavedAtUtc.Value;
                    oldest = slot;
                }
            }

            return oldest ?? slots[0];
        }
    }
}
