using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Items
{
    /// <summary>
    /// The inventory of a player, a chest or a shop. It is a bag limited by slots and/or weight, with equipment
    /// slots, built on <see cref="InventoryModel"/>. Items come from the <see cref="ItemDatabase"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/Inventory/Inventory")]
    public sealed class Inventory : MonoBehaviour
    {
        [Serializable]
        public sealed class StartingItem
        {
            public ItemDefinition Item;
            [Min(1)] public int Count = 1;
        }

        private static readonly List<Inventory> s_all = new List<Inventory>();

        [Tooltip("Where items are looked up. Empty uses the database named StudioItemDatabase in Resources.")]
        [SerializeField] private ItemDatabase _database;
        [Tooltip("Slots in the bag. 0 means no limit.")]
        [SerializeField, Min(0)] private int _slotCount = 24;
        [Tooltip("The most the inventory can weigh. 0 means no limit.")]
        [SerializeField, Min(0f)] private float _maxWeight;
        [SerializeField] private string[] _equipmentSlots = { "Head", "Body", "Weapon" };
        [Tooltip("The inventory that the on-screen view, commands and pickups use by default. Turn it on for the player's.")]
        [SerializeField] private bool _isMain = true;
        [SerializeField] private StartingItem[] _startingItems = new StartingItem[0];

        private readonly Dictionary<string, IItemInfo> _extra = new Dictionary<string, IItemInfo>();
        private InventoryModel _model;

        /// <summary>The player's inventory: the first enabled one marked as main.</summary>
        public static Inventory Main
        {
            get
            {
                for (var i = 0; i < s_all.Count; i++)
                {
                    if (s_all[i] != null && s_all[i]._isMain)
                    {
                        return s_all[i];
                    }
                }

                return null;
            }
        }

        public ItemDatabase Database => _database != null ? _database : ItemDatabase.Default;

        /// <summary>The rules and the contents. Created on first use.</summary>
        public InventoryModel Model
        {
            get
            {
                EnsureModel();
                return _model;
            }
        }

        public bool IsMain => _isMain;

        public event Action Changed;

        private void Awake()
        {
            EnsureModel();
        }

        private void OnEnable()
        {
            if (!s_all.Contains(this))
            {
                s_all.Add(this);
            }
        }

        private void OnDisable()
        {
            s_all.Remove(this);
        }

        /// <summary>The definition behind an id, or null.</summary>
        public ItemDefinition Find(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return null;
            }

            if (_extra.TryGetValue(itemId, out var extra))
            {
                return extra as ItemDefinition;
            }

            var database = Database;
            return database != null ? database.TryGet(itemId) : null;
        }

        public int CountOf(ItemDefinition item) => item == null ? 0 : Model.CountOf(item.Id);

        public bool Has(ItemDefinition item, int count = 1) => item != null && Model.Has(item.Id, count);

        public bool CanAdd(ItemDefinition item, int count = 1)
        {
            return Register(item) && Model.CanAdd(item.Id, count);
        }

        /// <summary>Adds as many as fit. Returns how many went in.</summary>
        public int Add(ItemDefinition item, int count = 1)
        {
            return Register(item) ? Model.Add(item.Id, count) : 0;
        }

        /// <summary>Adds by id. The item must be in the database. Returns how many went in.</summary>
        public int Add(string itemId, int count = 1)
        {
            return Find(itemId) != null ? Model.Add(itemId, count) : 0;
        }

        public int Remove(ItemDefinition item, int count = 1)
        {
            return item == null ? 0 : Model.Remove(item.Id, count);
        }

        public int Remove(string itemId, int count = 1)
        {
            return Model.Remove(itemId, count);
        }

        public bool Equip(ItemDefinition item, out string reason)
        {
            if (item == null)
            {
                reason = "No item.";
                return false;
            }

            Register(item);
            return Model.Equip(item.Id, out reason);
        }

        public bool Unequip(string slot, out string reason)
        {
            return Model.Unequip(slot, out reason);
        }

        public void Clear()
        {
            Model.Clear();
        }

        /// <summary>Loads a saved snapshot. Returns how many items could not be restored.</summary>
        public int Restore(InventorySnapshot snapshot)
        {
            return Model.Restore(snapshot);
        }

        private bool Register(ItemDefinition item)
        {
            if (item == null || string.IsNullOrEmpty(item.Id))
            {
                return false;
            }

            EnsureModel();
            var database = Database;
            if (database == null || database.TryGet(item.Id) == null)
            {
                _extra[item.Id] = item;
            }

            return true;
        }

        private IItemInfo Lookup(string itemId)
        {
            return Find(itemId);
        }

        private void EnsureModel()
        {
            if (_model != null)
            {
                return;
            }

            _model = new InventoryModel(Lookup, _slotCount, _maxWeight, _equipmentSlots);
            _model.Changed += RaiseChanged;

            for (var i = 0; i < _startingItems.Length; i++)
            {
                var starting = _startingItems[i];
                if (starting != null && starting.Item != null)
                {
                    Register(starting.Item);
                    _model.Add(starting.Item.Id, Mathf.Max(1, starting.Count));
                }
            }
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
