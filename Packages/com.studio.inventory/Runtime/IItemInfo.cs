namespace Studio.Runtime.Items
{
    /// <summary>
    /// What the inventory rules need to know about an item. <see cref="ItemDefinition"/> implements it; tests and other
    /// sources can implement it without creating assets.
    /// </summary>
    public interface IItemInfo
    {
        string Id { get; }

        /// <summary>Weight of one unit.</summary>
        float Weight { get; }

        /// <summary>How many fit in one stack. 1 means it does not stack.</summary>
        int MaxStack { get; }

        /// <summary>The equipment slot it goes in, or empty when it cannot be equipped.</summary>
        string EquipSlot { get; }
    }
}
