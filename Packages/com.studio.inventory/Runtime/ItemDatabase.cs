using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Items
{
    /// <summary>
    /// Every item of the game, so an id found in a save or a command can be turned back into an item. The one named
    /// <c>StudioItemDatabase</c> in a Resources folder is used by default.
    /// </summary>
    [CreateAssetMenu(fileName = "StudioItemDatabase", menuName = "Studio/Item Database", order = 401)]
    public sealed class ItemDatabase : ScriptableObject
    {
        /// <summary>The name an inventory looks for in Resources when it has no database assigned.</summary>
        public const string ResourceName = "StudioItemDatabase";

        [SerializeField] private List<ItemDefinition> _items = new List<ItemDefinition>();

        private static ItemDatabase s_default;

        private Dictionary<string, ItemDefinition> _index;

        /// <summary>The default database from Resources, or null when the project has none.</summary>
        public static ItemDatabase Default
        {
            get
            {
                if (s_default == null)
                {
                    s_default = Resources.Load<ItemDatabase>(ResourceName);
                }

                return s_default;
            }
        }

        public IReadOnlyList<ItemDefinition> Items => _items;

        public int Count => _items.Count;

        /// <summary>Finds an item by id. Returns null when there is none.</summary>
        public ItemDefinition TryGet(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            BuildIndex();
            return _index.TryGetValue(id, out var item) ? item : null;
        }

        public bool Contains(ItemDefinition item)
        {
            return item != null && _items.Contains(item);
        }

        /// <summary>Adds an item once. Returns false when it was already there.</summary>
        public bool Add(ItemDefinition item)
        {
            if (item == null || _items.Contains(item))
            {
                return false;
            }

            _items.Add(item);
            _index = null;
            return true;
        }

        public bool Remove(ItemDefinition item)
        {
            var removed = _items.Remove(item);
            _index = null;
            return removed;
        }

        private void OnEnable()
        {
            _index = null;
        }

        private void OnValidate()
        {
            _index = null;
        }

        private void BuildIndex()
        {
            if (_index != null)
            {
                return;
            }

            _index = new Dictionary<string, ItemDefinition>();
            for (var i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                if (item != null && !string.IsNullOrEmpty(item.Id) && !_index.ContainsKey(item.Id))
                {
                    _index.Add(item.Id, item);
                }
            }
        }
    }
}
