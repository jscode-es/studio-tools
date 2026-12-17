using System;
using System.Collections.Generic;

namespace Studio.Runtime.Items
{
    /// <summary>One slot of the bag as it is saved. An empty id keeps the slot's place.</summary>
    [Serializable]
    public sealed class StackData
    {
        public string ItemId;
        public int Count;
    }

    /// <summary>One equipped item as it is saved.</summary>
    [Serializable]
    public sealed class EquippedData
    {
        public string Slot;
        public string ItemId;
    }

    /// <summary>The whole inventory in a form JsonUtility can store.</summary>
    [Serializable]
    public sealed class InventorySnapshot
    {
        public List<StackData> Stacks = new List<StackData>();
        public List<EquippedData> Equipped = new List<EquippedData>();
    }
}
