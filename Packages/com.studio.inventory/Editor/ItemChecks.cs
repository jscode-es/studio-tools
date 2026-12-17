using System;
using System.Collections.Generic;
using Studio.Runtime.Items;

namespace Studio.Editor.Modules.InventorySystem
{
    /// <summary>Finds items that cannot work or will confuse someone: repeated or invalid ids, missing icons and names.</summary>
    public static class ItemChecks
    {
        /// <summary>The problems of every item in the list. Items without problems are not in the result.</summary>
        public static Dictionary<ItemDefinition, List<ItemIssue>> Evaluate(IReadOnlyList<ItemDefinition> items)
        {
            var result = new Dictionary<ItemDefinition, List<ItemIssue>>();
            if (items == null)
            {
                return result;
            }

            var byId = new Dictionary<string, List<ItemDefinition>>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null || string.IsNullOrEmpty(item.Id))
                {
                    continue;
                }

                if (!byId.TryGetValue(item.Id, out var list))
                {
                    list = new List<ItemDefinition>();
                    byId.Add(item.Id, list);
                }

                list.Add(item);
            }

            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null || result.ContainsKey(item))
                {
                    continue;
                }

                var issues = new List<ItemIssue>();
                CheckId(item, byId, issues);
                CheckPresentation(item, issues);
                CheckBehaviour(item, issues);
                if (issues.Count > 0)
                {
                    result.Add(item, issues);
                }
            }

            return result;
        }

        /// <summary>How many entries of the list are empty (the asset was deleted).</summary>
        public static int CountMissing(IReadOnlyList<ItemDefinition> items)
        {
            var missing = 0;
            if (items == null)
            {
                return 0;
            }

            for (var i = 0; i < items.Count; i++)
            {
                if (items[i] == null)
                {
                    missing++;
                }
            }

            return missing;
        }

        public static bool HasProblems(IReadOnlyList<ItemIssue> issues)
        {
            for (var i = 0; i < issues.Count; i++)
            {
                if (issues[i].Severity >= ItemIssueSeverity.Warning)
                {
                    return true;
                }
            }

            return false;
        }

        public static ItemIssueSeverity Worst(IReadOnlyList<ItemIssue> issues)
        {
            var worst = ItemIssueSeverity.Info;
            for (var i = 0; i < issues.Count; i++)
            {
                if (issues[i].Severity > worst)
                {
                    worst = issues[i].Severity;
                }
            }

            return worst;
        }

        private static void CheckId(ItemDefinition item, Dictionary<string, List<ItemDefinition>> byId, List<ItemIssue> issues)
        {
            if (string.IsNullOrEmpty(item.Id))
            {
                issues.Add(new ItemIssue(ItemIssueSeverity.Error, "It has no id, so it cannot be saved or found."));
                return;
            }

            if (!ItemIdRules.IsValid(item.Id))
            {
                issues.Add(new ItemIssue(ItemIssueSeverity.Error, "The id '" + item.Id + "' has characters other than lowercase letters, digits, '_' and '-'."));
            }

            if (byId.TryGetValue(item.Id, out var same) && same.Count > 1)
            {
                var others = new List<string>();
                for (var i = 0; i < same.Count; i++)
                {
                    if (same[i] != item)
                    {
                        others.Add("'" + same[i].name + "'");
                    }
                }

                issues.Add(new ItemIssue(ItemIssueSeverity.Error, "The id '" + item.Id + "' is also used by " + string.Join(", ", others) + ". Only one of them can be found."));
            }
        }

        private static void CheckPresentation(ItemDefinition item, List<ItemIssue> issues)
        {
            if (string.IsNullOrWhiteSpace(item.RawDisplayName))
            {
                issues.Add(new ItemIssue(ItemIssueSeverity.Warning, "It has no display name, so the id is shown instead."));
            }

            if (item.Icon == null)
            {
                issues.Add(new ItemIssue(ItemIssueSeverity.Warning, "It has no icon."));
            }

            if (string.IsNullOrWhiteSpace(item.Description))
            {
                issues.Add(new ItemIssue(ItemIssueSeverity.Info, "It has no description."));
            }
        }

        private static void CheckBehaviour(ItemDefinition item, List<ItemIssue> issues)
        {
            if (item.Equippable && item.Stackable)
            {
                issues.Add(new ItemIssue(ItemIssueSeverity.Warning, "It can be equipped and stacks. Equipment normally has a stack size of 1."));
            }

            if ((item.Category == ItemCategory.Weapon || item.Category == ItemCategory.Armor) && !item.Equippable)
            {
                issues.Add(new ItemIssue(ItemIssueSeverity.Info, "It is a " + item.Category + " but has no equipment slot."));
            }
        }
    }
}
