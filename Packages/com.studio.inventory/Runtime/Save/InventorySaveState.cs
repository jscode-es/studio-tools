using Studio.Runtime.Save;
using UnityEngine;

namespace Studio.Runtime.Items
{
    /// <summary>
    /// Saves an <see cref="Inventory"/> with the Studio Save System: the bag slot by slot and what is equipped. It only
    /// exists when the Save System (com.studio.save) is installed. Put it next to a Saveable on the same object.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Inventory), typeof(Saveable))]
    [AddComponentMenu("Studio/Inventory/Inventory Save State")]
    public sealed class InventorySaveState : SaveableState<InventorySnapshot>
    {
        protected override InventorySnapshot Capture()
        {
            return GetComponent<Inventory>().Model.ToSnapshot();
        }

        protected override void Restore(InventorySnapshot state)
        {
            var lost = GetComponent<Inventory>().Restore(state);
            if (lost > 0)
            {
                Debug.LogWarning("Inventory: " + lost + " item(s) of the save no longer exist or no longer fit, and were dropped.", this);
            }
        }
    }
}
