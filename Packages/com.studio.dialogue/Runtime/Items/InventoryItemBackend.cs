using Studio.Runtime.Items;
using UnityEngine;

namespace Studio.Runtime.Dialogue
{
    /// <summary>
    /// Lets dialogues and quests use the main <see cref="Inventory"/>: item conditions, give and take actions, Collect
    /// objectives and quest rewards. It only exists when the Inventory module (com.studio.inventory) is installed.
    /// </summary>
    internal sealed class InventoryItemBackend : IItemBackend
    {
        public int CountOf(string itemId)
        {
            var inventory = Inventory.Main;
            return inventory != null && !string.IsNullOrEmpty(itemId) ? inventory.Model.CountOf(ItemIdRules.Normalise(itemId)) : 0;
        }

        public int Add(string itemId, int count)
        {
            var inventory = Inventory.Main;
            return inventory != null && !string.IsNullOrEmpty(itemId) ? inventory.Add(ItemIdRules.Normalise(itemId), count) : 0;
        }

        public int Remove(string itemId, int count)
        {
            var inventory = Inventory.Main;
            return inventory != null && !string.IsNullOrEmpty(itemId) ? inventory.Remove(ItemIdRules.Normalise(itemId), count) : 0;
        }
    }

    internal static class InventoryBackendInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            DialogueServices.Items = new InventoryItemBackend();
        }
    }
}
