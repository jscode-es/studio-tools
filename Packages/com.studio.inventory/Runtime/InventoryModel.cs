using System;
using System.Collections.Generic;

namespace Studio.Runtime.Items
{
    /// <summary>
    /// The rules of an inventory with no Unity objects in them: a bag limited by a number of slots and/or by total
    /// weight, stacking, and equipment slots. <see cref="Inventory"/> wraps it for scenes.
    /// </summary>
    public sealed class InventoryModel
    {
        private const float WeightTolerance = 0.0001f;

        private readonly Func<string, IItemInfo> _lookup;
        private readonly List<ItemStack> _stacks = new List<ItemStack>();
        private readonly Dictionary<string, string> _equipped = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _equipmentSlots = new List<string>();

        /// <param name="lookup">Finds an item by id. Returns null for an unknown item.</param>
        /// <param name="slotCount">How many slots the bag has. 0 means no limit.</param>
        /// <param name="maxWeight">The most the inventory can weigh. 0 means no limit.</param>
        /// <param name="equipmentSlots">The names of the places where items can be equipped.</param>
        public InventoryModel(Func<string, IItemInfo> lookup, int slotCount, float maxWeight, IEnumerable<string> equipmentSlots)
        {
            _lookup = lookup ?? throw new ArgumentNullException(nameof(lookup));
            SlotCount = Math.Max(0, slotCount);
            MaxWeight = Math.Max(0f, maxWeight);

            if (equipmentSlots != null)
            {
                foreach (var slot in equipmentSlots)
                {
                    var name = string.IsNullOrWhiteSpace(slot) ? string.Empty : slot.Trim();
                    if (name.Length > 0 && !ContainsSlot(name))
                    {
                        _equipmentSlots.Add(name);
                    }
                }
            }

            for (var i = 0; i < SlotCount; i++)
            {
                _stacks.Add(default);
            }
        }

        /// <summary>Number of slots in the bag, or 0 when it has no slot limit.</summary>
        public int SlotCount { get; }

        /// <summary>Weight limit, or 0 when there is none.</summary>
        public float MaxWeight { get; }

        public bool HasSlotLimit => SlotCount > 0;

        public bool HasWeightLimit => MaxWeight > 0f;

        /// <summary>
        /// The bag. With a slot limit it always has <see cref="SlotCount"/> entries, empty ones included, so the index
        /// is the position in the grid. Without a limit it only holds the stacks that exist.
        /// </summary>
        public IReadOnlyList<ItemStack> Stacks => _stacks;

        public IReadOnlyList<string> EquipmentSlots => _equipmentSlots;

        /// <summary>Raised after anything changes.</summary>
        public event Action Changed;

        /// <summary>What the inventory weighs, bag and equipment together.</summary>
        public float TotalWeight
        {
            get
            {
                var total = 0f;
                for (var i = 0; i < _stacks.Count; i++)
                {
                    var stack = _stacks[i];
                    if (!stack.IsEmpty)
                    {
                        total += WeightOf(stack.ItemId) * stack.Count;
                    }
                }

                foreach (var pair in _equipped)
                {
                    total += WeightOf(pair.Value);
                }

                return total;
            }
        }

        /// <summary>How many of the item are in the bag (not counting what is equipped).</summary>
        public int CountOf(string itemId)
        {
            var total = 0;
            for (var i = 0; i < _stacks.Count; i++)
            {
                if (!_stacks[i].IsEmpty && _stacks[i].ItemId == itemId)
                {
                    total += _stacks[i].Count;
                }
            }

            return total;
        }

        public bool Has(string itemId, int count = 1)
        {
            return count <= 0 || CountOf(itemId) >= count;
        }

        /// <summary>The id of the item equipped in the slot, or an empty string.</summary>
        public string GetEquipped(string slot)
        {
            return slot != null && _equipped.TryGetValue(slot, out var id) ? id : string.Empty;
        }

        public bool IsEquipped(string itemId)
        {
            foreach (var pair in _equipped)
            {
                if (pair.Value == itemId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>How many of the amount would fit right now, by slots, stack sizes and weight.</summary>
        public int AddableCount(string itemId, int count)
        {
            var info = _lookup(itemId);
            if (info == null || count <= 0)
            {
                return 0;
            }

            long allowed = count;
            if (HasWeightLimit && info.Weight > 0f)
            {
                var byWeight = (long)Math.Floor((MaxWeight - TotalWeight + WeightTolerance) / info.Weight);
                allowed = Math.Min(allowed, Math.Max(0L, byWeight));
            }

            var stackMax = Math.Max(1, info.MaxStack);
            long room = 0;
            var emptySlots = 0;
            for (var i = 0; i < _stacks.Count; i++)
            {
                var stack = _stacks[i];
                if (stack.IsEmpty)
                {
                    emptySlots++;
                }
                else if (stack.ItemId == itemId && stack.Count < stackMax)
                {
                    room += stackMax - stack.Count;
                }
            }

            room = HasSlotLimit ? room + (long)emptySlots * stackMax : long.MaxValue;
            return (int)Math.Min(allowed, room);
        }

        public bool CanAdd(string itemId, int count)
        {
            return count > 0 && AddableCount(itemId, count) >= count;
        }

        /// <summary>Adds as many as fit and returns how many went in. Nothing is lost: the rest is simply not added.</summary>
        public int Add(string itemId, int count)
        {
            var added = AddCore(itemId, count);
            if (added > 0)
            {
                RaiseChanged();
            }

            return added;
        }

        /// <summary>Takes up to the amount out of the bag and returns how many were taken.</summary>
        public int Remove(string itemId, int count)
        {
            var removed = RemoveCore(itemId, count);
            if (removed > 0)
            {
                RaiseChanged();
            }

            return removed;
        }

        /// <summary>Puts one item of the bag into its equipment slot, sending what was there back to the bag.</summary>
        public bool Equip(string itemId, out string reason)
        {
            reason = string.Empty;
            var info = _lookup(itemId);
            if (info == null)
            {
                reason = "Unknown item.";
                return false;
            }

            var slot = ResolveSlot(info.EquipSlot);
            if (string.IsNullOrEmpty(info.EquipSlot))
            {
                reason = "It cannot be equipped.";
                return false;
            }

            if (slot == null)
            {
                reason = "There is no equipment slot '" + info.EquipSlot + "'.";
                return false;
            }

            if (CountOf(itemId) < 1)
            {
                reason = "It is not in the bag.";
                return false;
            }

            RemoveCore(itemId, 1);
            var hadPrevious = _equipped.TryGetValue(slot, out var previous);
            if (hadPrevious)
            {
                _equipped.Remove(slot);
                if (AddableCount(previous, 1) < 1)
                {
                    _equipped[slot] = previous;
                    AddCore(itemId, 1);
                    reason = "There is no room to swap the equipped item back.";
                    return false;
                }

                AddCore(previous, 1);
            }

            _equipped[slot] = itemId;
            RaiseChanged();
            return true;
        }

        /// <summary>Takes the item out of the equipment slot and puts it in the bag.</summary>
        public bool Unequip(string slot, out string reason)
        {
            reason = string.Empty;
            var resolved = ResolveSlot(slot);
            if (resolved == null || !_equipped.TryGetValue(resolved, out var itemId))
            {
                reason = "Nothing is equipped there.";
                return false;
            }

            _equipped.Remove(resolved);
            if (AddableCount(itemId, 1) < 1)
            {
                _equipped[resolved] = itemId;
                reason = "There is no room in the bag.";
                return false;
            }

            AddCore(itemId, 1);
            RaiseChanged();
            return true;
        }

        /// <summary>Moves a stack to another slot of the bag: onto an empty slot, merged into the same item, or swapped.</summary>
        public bool Move(int from, int to)
        {
            if (from == to || from < 0 || to < 0 || from >= _stacks.Count || to >= _stacks.Count || _stacks[from].IsEmpty)
            {
                return false;
            }

            var source = _stacks[from];
            var target = _stacks[to];

            if (target.IsEmpty)
            {
                _stacks[to] = source;
                ClearSlot(from);
            }
            else if (target.ItemId == source.ItemId)
            {
                var info = _lookup(source.ItemId);
                var stackMax = info == null ? 1 : Math.Max(1, info.MaxStack);
                var moved = Math.Min(source.Count, Math.Max(0, stackMax - target.Count));
                if (moved <= 0)
                {
                    _stacks[to] = source;
                    _stacks[from] = target;
                }
                else
                {
                    _stacks[to] = target.WithCount(target.Count + moved);
                    if (source.Count - moved > 0)
                    {
                        _stacks[from] = source.WithCount(source.Count - moved);
                    }
                    else
                    {
                        ClearSlot(from);
                    }
                }
            }
            else
            {
                _stacks[to] = source;
                _stacks[from] = target;
            }

            RaiseChanged();
            return true;
        }

        public void Clear()
        {
            for (var i = _stacks.Count - 1; i >= 0; i--)
            {
                ClearSlot(i);
            }

            _equipped.Clear();
            RaiseChanged();
        }

        public InventorySnapshot ToSnapshot()
        {
            var snapshot = new InventorySnapshot();
            for (var i = 0; i < _stacks.Count; i++)
            {
                var stack = _stacks[i];
                if (stack.IsEmpty && !HasSlotLimit)
                {
                    continue;
                }

                snapshot.Stacks.Add(new StackData { ItemId = stack.IsEmpty ? string.Empty : stack.ItemId, Count = stack.IsEmpty ? 0 : stack.Count });
            }

            foreach (var pair in _equipped)
            {
                snapshot.Equipped.Add(new EquippedData { Slot = pair.Key, ItemId = pair.Value });
            }

            return snapshot;
        }

        /// <summary>
        /// Replaces the contents with a saved snapshot. Items that no longer exist, or that do not fit any more, are
        /// dropped; the return value is how many of them were lost.
        /// </summary>
        public int Restore(InventorySnapshot snapshot)
        {
            var lost = 0;
            for (var i = _stacks.Count - 1; i >= 0; i--)
            {
                ClearSlot(i);
            }

            _equipped.Clear();
            if (snapshot == null)
            {
                RaiseChanged();
                return 0;
            }

            var leftovers = new List<ItemStack>();
            for (var i = 0; i < snapshot.Stacks.Count; i++)
            {
                var data = snapshot.Stacks[i];
                if (data == null || string.IsNullOrEmpty(data.ItemId) || data.Count <= 0)
                {
                    continue;
                }

                var info = _lookup(data.ItemId);
                if (info == null)
                {
                    lost += data.Count;
                    continue;
                }

                var stackMax = Math.Max(1, info.MaxStack);
                var placed = Math.Min(data.Count, stackMax);
                if (HasSlotLimit && i < _stacks.Count && _stacks[i].IsEmpty)
                {
                    _stacks[i] = new ItemStack(data.ItemId, placed);
                }
                else if (!HasSlotLimit)
                {
                    _stacks.Add(new ItemStack(data.ItemId, placed));
                }
                else
                {
                    placed = 0;
                }

                if (data.Count - placed > 0)
                {
                    leftovers.Add(new ItemStack(data.ItemId, data.Count - placed));
                }
            }

            for (var i = 0; i < snapshot.Equipped.Count; i++)
            {
                var data = snapshot.Equipped[i];
                if (data == null || string.IsNullOrEmpty(data.ItemId))
                {
                    continue;
                }

                var slot = ResolveSlot(data.Slot);
                if (_lookup(data.ItemId) == null)
                {
                    lost++;
                }
                else if (slot == null || _equipped.ContainsKey(slot))
                {
                    leftovers.Add(new ItemStack(data.ItemId, 1));
                }
                else
                {
                    _equipped[slot] = data.ItemId;
                }
            }

            for (var i = 0; i < leftovers.Count; i++)
            {
                var added = AddCore(leftovers[i].ItemId, leftovers[i].Count);
                lost += leftovers[i].Count - added;
            }

            RaiseChanged();
            return lost;
        }

        private int AddCore(string itemId, int count)
        {
            var amount = AddableCount(itemId, count);
            if (amount <= 0)
            {
                return 0;
            }

            var info = _lookup(itemId);
            var stackMax = Math.Max(1, info.MaxStack);
            var remaining = amount;

            for (var i = 0; i < _stacks.Count && remaining > 0; i++)
            {
                var stack = _stacks[i];
                if (stack.IsEmpty || stack.ItemId != itemId || stack.Count >= stackMax)
                {
                    continue;
                }

                var moved = Math.Min(remaining, stackMax - stack.Count);
                _stacks[i] = stack.WithCount(stack.Count + moved);
                remaining -= moved;
            }

            while (remaining > 0)
            {
                var moved = Math.Min(remaining, stackMax);
                var slot = HasSlotLimit ? FirstEmptySlot() : -1;
                if (HasSlotLimit)
                {
                    _stacks[slot] = new ItemStack(itemId, moved);
                }
                else
                {
                    _stacks.Add(new ItemStack(itemId, moved));
                }

                remaining -= moved;
            }

            return amount;
        }

        private int RemoveCore(string itemId, int count)
        {
            var wanted = Math.Min(count, CountOf(itemId));
            if (wanted <= 0)
            {
                return 0;
            }

            var remaining = wanted;
            for (var i = _stacks.Count - 1; i >= 0 && remaining > 0; i--)
            {
                var stack = _stacks[i];
                if (stack.IsEmpty || stack.ItemId != itemId)
                {
                    continue;
                }

                var taken = Math.Min(remaining, stack.Count);
                remaining -= taken;
                if (stack.Count - taken > 0)
                {
                    _stacks[i] = stack.WithCount(stack.Count - taken);
                }
                else
                {
                    ClearSlot(i);
                }
            }

            return wanted;
        }

        private void ClearSlot(int index)
        {
            if (HasSlotLimit)
            {
                _stacks[index] = default;
            }
            else
            {
                _stacks.RemoveAt(index);
            }
        }

        private int FirstEmptySlot()
        {
            for (var i = 0; i < _stacks.Count; i++)
            {
                if (_stacks[i].IsEmpty)
                {
                    return i;
                }
            }

            return -1;
        }

        private float WeightOf(string itemId)
        {
            var info = _lookup(itemId);
            return info == null ? 0f : Math.Max(0f, info.Weight);
        }

        private bool ContainsSlot(string name)
        {
            return ResolveSlot(name) != null;
        }

        private string ResolveSlot(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            for (var i = 0; i < _equipmentSlots.Count; i++)
            {
                if (string.Equals(_equipmentSlots[i], name.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return _equipmentSlots[i];
                }
            }

            return null;
        }

        private void RaiseChanged()
        {
            var handler = Changed;
            if (handler != null)
            {
                handler();
            }
        }
    }
}
