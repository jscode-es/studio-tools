#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Text;
using Studio.Runtime.Diagnostics;
using UnityEngine.Scripting;

namespace Studio.Runtime.Items.DebugCommands
{
    /// <summary>
    /// Inventory commands for the Debug Console (only present when the Studio Debug Console package is installed, and
    /// only in the Editor and development builds). They act on the main inventory.
    /// </summary>
    internal static class ItemCommands
    {
        [Preserve]
        [StudioCommand("give", Description = "Adds an item to the inventory: give <id> [count].")]
        private static string Give(string id, int count = 1)
        {
            if (!TryGetInventory(out var inventory, out var error))
            {
                return error;
            }

            var itemId = ItemIdRules.Normalise(id);
            var definition = inventory.Find(itemId);
            if (definition == null)
            {
                return "There is no item '" + itemId + "'. Use 'items' to list them.";
            }

            var added = inventory.Add(definition, count);
            return added == count
                ? "Added " + added + " x " + definition.DisplayName + "."
                : "Added " + added + " of " + count + " x " + definition.DisplayName + ": there is no room for the rest.";
        }

        [Preserve]
        [StudioCommand("take", Description = "Removes items from the inventory: take <id> [count].")]
        private static string Take(string id, int count = 1)
        {
            if (!TryGetInventory(out var inventory, out var error))
            {
                return error;
            }

            var itemId = ItemIdRules.Normalise(id);
            var removed = inventory.Remove(itemId, count);
            return removed > 0 ? "Removed " + removed + " x " + itemId + "." : "There is no '" + itemId + "' in the bag.";
        }

        [Preserve]
        [StudioCommand("clear", Description = "Empties the inventory and the equipment.")]
        private static string Clear()
        {
            if (!TryGetInventory(out var inventory, out var error))
            {
                return error;
            }

            inventory.Clear();
            return "The inventory is empty.";
        }

        [Preserve]
        [StudioCommand("items", Description = "Lists the ids of every item in the database.")]
        private static string Items()
        {
            if (!TryGetInventory(out var inventory, out var error))
            {
                return error;
            }

            var database = inventory.Database;
            if (database == null || database.Count == 0)
            {
                return "The item database is empty.";
            }

            var builder = new StringBuilder();
            for (var i = 0; i < database.Count; i++)
            {
                var item = database.Items[i];
                if (item != null)
                {
                    builder.Append(item.Id).Append("  ").Append(item.DisplayName).Append('\n');
                }
            }

            return builder.ToString().TrimEnd();
        }

        [Preserve]
        [StudioCommand("bag", Description = "Shows what the inventory holds and what is equipped.")]
        private static string Bag()
        {
            if (!TryGetInventory(out var inventory, out var error))
            {
                return error;
            }

            var model = inventory.Model;
            var builder = new StringBuilder();
            for (var i = 0; i < model.Stacks.Count; i++)
            {
                var stack = model.Stacks[i];
                if (!stack.IsEmpty)
                {
                    builder.Append(stack.ItemId).Append(" x").Append(stack.Count).Append('\n');
                }
            }

            for (var i = 0; i < model.EquipmentSlots.Count; i++)
            {
                var equipped = model.GetEquipped(model.EquipmentSlots[i]);
                if (!string.IsNullOrEmpty(equipped))
                {
                    builder.Append('[').Append(model.EquipmentSlots[i]).Append("] ").Append(equipped).Append('\n');
                }
            }

            return builder.Length == 0 ? "The inventory is empty." : builder.ToString().TrimEnd();
        }

        private static bool TryGetInventory(out Inventory inventory, out string error)
        {
            inventory = Inventory.Main;
            error = inventory == null ? "There is no main inventory in the scene. Enter Play mode with a player that has an Inventory." : string.Empty;
            return inventory != null;
        }
    }
}
#endif
