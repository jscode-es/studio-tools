using Studio.Runtime.Interaction;
using UnityEngine;

namespace Studio.Runtime.Items
{
    /// <summary>
    /// An <see cref="Interactable"/> that puts an item into the inventory of whoever uses it. If the inventory has
    /// no room for the whole stack the pickup is refused and stays where it is. It only exists when the Interaction
    /// System (com.studio.interaction) is installed.
    /// </summary>
    [AddComponentMenu("Studio/Inventory/Inventory Pickup")]
    public sealed class InventoryPickup : Interactable
    {
        [SerializeField] private ItemDefinition _item;
        [SerializeField, Min(1)] private int _count = 1;
        [SerializeField] private string _fullMessage = "Inventory full";

        public ItemDefinition Item => _item;

        public int Count => _count;

        private void Reset()
        {
            SetKind(InteractionKind.Pickup);
        }

        private void OnEnable()
        {
            OnInteracted.RemoveListener(Collect);
            OnInteracted.AddListener(Collect);
        }

        protected override bool CheckCustomCondition(Interactor interactor, out string reason)
        {
            reason = string.Empty;
            if (_item == null)
            {
                reason = "Nothing to pick up";
                return false;
            }

            var inventory = FindInventory(interactor);
            if (inventory == null)
            {
                reason = "No inventory";
                return false;
            }

            if (!inventory.CanAdd(_item, _count))
            {
                reason = _fullMessage;
                return false;
            }

            return true;
        }

        private void Collect(Interactor interactor)
        {
            var inventory = FindInventory(interactor);
            if (inventory != null && _item != null)
            {
                inventory.Add(_item, _count);
            }
        }

        private static Inventory FindInventory(Interactor interactor)
        {
            if (interactor != null)
            {
                var inventory = interactor.GetComponentInParent<Inventory>();
                if (inventory == null)
                {
                    inventory = interactor.GetComponentInChildren<Inventory>();
                }

                if (inventory != null)
                {
                    return inventory;
                }
            }

            return Inventory.Main;
        }
    }
}
