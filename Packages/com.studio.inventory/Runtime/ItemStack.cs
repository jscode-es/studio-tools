namespace Studio.Runtime.Items
{
    /// <summary>A number of the same item in one slot of the bag.</summary>
    public readonly struct ItemStack
    {
        public ItemStack(string itemId, int count)
        {
            ItemId = itemId;
            Count = count;
        }

        public string ItemId { get; }

        public int Count { get; }

        public bool IsEmpty => Count <= 0 || string.IsNullOrEmpty(ItemId);

        public ItemStack WithCount(int count)
        {
            return new ItemStack(ItemId, count);
        }
    }
}
