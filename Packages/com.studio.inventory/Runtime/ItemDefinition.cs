using UnityEngine;

namespace Studio.Runtime.Items
{
    /// <summary>
    /// One kind of item, as an asset: what it is called, how it looks and how it behaves in an inventory. Create them
    /// with <c>Assets &gt; Create &gt; Studio &gt; Item</c> or from the Inventory window, and keep them in the
    /// <see cref="ItemDatabase"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "NewItem", menuName = "Studio/Item", order = 400)]
    public sealed class ItemDefinition : ScriptableObject, IItemInfo
    {
        [Tooltip("Lowercase letters, digits, '_' and '-'. It is stored in saves, so never change it once the game has shipped.")]
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField, TextArea(2, 4)] private string _description = string.Empty;
        [SerializeField] private Sprite _icon;
        [SerializeField] private ItemCategory _category = ItemCategory.Misc;
        [SerializeField] private ItemRarity _rarity = ItemRarity.Common;
        [SerializeField, Min(0f)] private float _weight = 1f;
        [Tooltip("How many fit in one stack. 1 means it does not stack.")]
        [SerializeField, Min(1)] private int _maxStack = 1;
        [Tooltip("The equipment slot it goes in (for example Weapon). Leave empty when it cannot be equipped.")]
        [SerializeField] private string _equipSlot = string.Empty;
        [SerializeField, Min(0)] private int _value;

        public string Id => _id;

        public string DisplayName => string.IsNullOrWhiteSpace(_displayName) ? _id : _displayName;

        public string RawDisplayName => _displayName;

        public string Description => _description;

        public Sprite Icon => _icon;

        public ItemCategory Category => _category;

        public ItemRarity Rarity => _rarity;

        public float Weight => _weight;

        public int MaxStack => Mathf.Max(1, _maxStack);

        public string EquipSlot => _equipSlot ?? string.Empty;

        /// <summary>What the item is worth. Not used by the inventory; it is there for shops and loot.</summary>
        public int Value => _value;

        public bool Stackable => MaxStack > 1;

        public bool Equippable => !string.IsNullOrWhiteSpace(_equipSlot);

        /// <summary>Sets the main fields from code. Used by the editor tools and the tests.</summary>
        public void Configure(string id, string displayName, float weight, int maxStack, string equipSlot)
        {
            _id = id ?? string.Empty;
            _displayName = displayName ?? string.Empty;
            _weight = Mathf.Max(0f, weight);
            _maxStack = Mathf.Max(1, maxStack);
            _equipSlot = equipSlot ?? string.Empty;
        }

        public void SetPresentation(Sprite icon, ItemCategory category, ItemRarity rarity, string description)
        {
            _icon = icon;
            _category = category;
            _rarity = rarity;
            _description = description ?? string.Empty;
        }
    }
}
