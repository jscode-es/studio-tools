using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Runtime.Items
{
    /// <summary>
    /// The inventory on screen: the bag as a grid, the equipment, and the details of the selected item with its
    /// actions. It builds its own UI Toolkit elements, so it only needs a UIDocument next to it. Assign the Studio UI
    /// Kit style sheet in <c>Theme Sheet</c> to take the look of the rest of your interface.
    /// </summary>
    /// <remarks>
    /// To move a stack, select it, press Move and click the slot it should go to.
    /// </remarks>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    [AddComponentMenu("Studio/Inventory/Inventory View")]
    public sealed class InventoryView : MonoBehaviour
    {
        private const string BaseSheetPath = "StudioInventory/ViewBase";
        private const string ThemedSheetPath = "StudioInventory/ViewThemed";

        [SerializeField] private Inventory _inventory;
        [SerializeField] private PanelSettings _panelSettings;
        [SerializeField] private StyleSheet _themeSheet;
        [SerializeField, Range(3, 10)] private int _columns = 6;
        [SerializeField] private bool _startOpen;

        private UIDocument _document;
        private PanelSettings _ownedSettings;
        private Inventory _bound;
        private VisualElement _layer;
        private VisualElement _grid;
        private VisualElement _equipment;
        private Label _weight;
        private Label _name;
        private Label _meta;
        private Label _description;
        private Label _message;
        private Button _primary;
        private Button _move;
        private Button _discard;
        private bool _open;
        private bool _openApplied;
        private bool _dirty = true;
        private int _selected = -1;
        private string _selectedEquipment = string.Empty;
        private bool _moveArmed;
        private float _searchTimer;

        public bool IsOpen => _open;

        public Inventory Inventory
        {
            get => _inventory;
            set => _inventory = value;
        }

        private void OnEnable()
        {
            _document = GetComponent<UIDocument>();
            if (_document.panelSettings == null)
            {
                _document.panelSettings = _panelSettings != null ? _panelSettings : CreateFallbackSettings();
            }

            _open = _startOpen;
            _openApplied = !_open;
            _dirty = true;
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void OnDestroy()
        {
            if (_ownedSettings != null)
            {
                Destroy(_ownedSettings);
            }
        }

        public void Open()
        {
            SetOpen(true);
        }

        public void Close()
        {
            SetOpen(false);
        }

        public void Toggle()
        {
            SetOpen(!_open);
        }

        /// <summary>Moves the selection one step. Used by the keyboard and gamepad input.</summary>
        public void Navigate(Vector2Int step)
        {
            var model = _bound != null ? _bound.Model : null;
            if (!_open || model == null || model.Stacks.Count == 0)
            {
                return;
            }

            var next = Mathf.Clamp((_selected < 0 ? 0 : _selected) + step.x + step.y * _columns, 0, VisibleSlots(model) - 1);
            SelectSlot(next);
        }

        /// <summary>Runs the main action of the selection: equip, or unequip.</summary>
        public void Submit()
        {
            if (_open)
            {
                RunPrimary();
            }
        }

        private void SetOpen(bool open)
        {
            _open = open;
            _openApplied = false;
            if (!open)
            {
                _moveArmed = false;
            }
        }

        private void Update()
        {
            if (_inventory == null)
            {
                _searchTimer -= Time.unscaledDeltaTime;
                if (_searchTimer <= 0f)
                {
                    _searchTimer = 1f;
                    _inventory = Inventory.Main;
                }
            }

            if (_inventory != _bound)
            {
                Unbind();
                Bind(_inventory);
            }

            if (!EnsureBuilt())
            {
                return;
            }

            if (!_openApplied)
            {
                _openApplied = true;
                _layer.style.display = _open ? DisplayStyle.Flex : DisplayStyle.None;
                _dirty = true;
            }

            if (_open && _dirty)
            {
                _dirty = false;
                Rebuild();
            }
        }

        private void Bind(Inventory inventory)
        {
            _bound = inventory;
            if (_bound != null)
            {
                _bound.Changed += OnChanged;
            }

            _selected = -1;
            _selectedEquipment = string.Empty;
            _dirty = true;
        }

        private void Unbind()
        {
            if (_bound != null)
            {
                _bound.Changed -= OnChanged;
            }

            _bound = null;
        }

        private void OnChanged()
        {
            _dirty = true;
        }

        private bool EnsureBuilt()
        {
            if (_layer != null && _layer.panel != null)
            {
                return true;
            }

            if (_document == null)
            {
                return false;
            }

            var root = _document.rootVisualElement;
            if (root == null)
            {
                return false;
            }

            if (_layer != null)
            {
                _layer.RemoveFromHierarchy();
            }

            AddSheet(root, Resources.Load<StyleSheet>(BaseSheetPath));
            if (_themeSheet != null)
            {
                AddSheet(root, _themeSheet);
                AddSheet(root, Resources.Load<StyleSheet>(ThemedSheetPath));
            }

            _layer = new VisualElement { name = "inventory-view" };
            _layer.AddToClassList("siv-layer");

            var panel = new VisualElement();
            panel.AddToClassList("siv-panel");

            var header = new VisualElement();
            header.AddToClassList("siv-header");
            var title = new Label("Inventory");
            title.AddToClassList("siv-title");
            _weight = new Label();
            _weight.AddToClassList("siv-weight");
            header.Add(title);
            header.Add(_weight);
            panel.Add(header);

            var body = new VisualElement();
            body.AddToClassList("siv-body");

            var left = new VisualElement();
            left.AddToClassList("siv-left");
            _grid = new VisualElement();
            _grid.AddToClassList("siv-grid");
            left.Add(_grid);
            body.Add(left);

            var right = new VisualElement();
            right.AddToClassList("siv-right");
            _equipment = new VisualElement();
            _equipment.AddToClassList("siv-equipment");
            right.Add(_equipment);

            _name = new Label();
            _name.AddToClassList("siv-name");
            _meta = new Label();
            _meta.AddToClassList("siv-meta");
            _description = new Label();
            _description.AddToClassList("siv-description");
            right.Add(_name);
            right.Add(_meta);
            right.Add(_description);

            var actions = new VisualElement();
            actions.AddToClassList("siv-actions");
            _primary = new Button(RunPrimary);
            _move = new Button(ArmMove) { text = "Move" };
            _discard = new Button(DiscardOne) { text = "Discard 1" };
            actions.Add(_primary);
            actions.Add(_move);
            actions.Add(_discard);
            right.Add(actions);

            _message = new Label();
            _message.AddToClassList("siv-message");
            right.Add(_message);

            body.Add(right);
            panel.Add(body);
            _layer.Add(panel);
            root.Add(_layer);

            _openApplied = false;
            _dirty = true;
            return true;
        }

        private void Rebuild()
        {
            var model = _bound != null ? _bound.Model : null;
            _grid.Clear();
            _equipment.Clear();

            if (model == null)
            {
                _weight.text = "No inventory";
                ShowDetails(default, string.Empty);
                return;
            }

            _weight.text = FormatWeight(model);

            var visible = VisibleSlots(model);
            _grid.style.width = _columns * 64f + 2f;
            for (var i = 0; i < visible; i++)
            {
                _grid.Add(BuildSlot(model, i));
            }

            for (var i = 0; i < model.EquipmentSlots.Count; i++)
            {
                _equipment.Add(BuildEquipmentRow(model, model.EquipmentSlots[i]));
            }

            RefreshDetails(model);
        }

        private VisualElement BuildSlot(InventoryModel model, int index)
        {
            var slot = new VisualElement();
            slot.AddToClassList("siv-slot");
            if (index == _selected && string.IsNullOrEmpty(_selectedEquipment))
            {
                slot.AddToClassList("siv-slot--selected");
            }

            if (index < model.Stacks.Count && !model.Stacks[index].IsEmpty)
            {
                var stack = model.Stacks[index];
                var definition = _bound.Find(stack.ItemId);
                if (definition != null)
                {
                    slot.AddToClassList("siv-rarity--" + definition.Rarity.ToString().ToLowerInvariant());
                    var icon = new Image { sprite = definition.Icon, scaleMode = ScaleMode.ScaleToFit };
                    icon.AddToClassList("siv-icon");
                    icon.pickingMode = PickingMode.Ignore;
                    slot.Add(icon);
                    if (definition.Icon == null)
                    {
                        var fallback = new Label(Initials(definition.DisplayName));
                        fallback.AddToClassList("siv-initials");
                        fallback.pickingMode = PickingMode.Ignore;
                        slot.Add(fallback);
                    }
                }

                if (stack.Count > 1)
                {
                    var count = new Label(stack.Count.ToString(CultureInfo.InvariantCulture));
                    count.AddToClassList("siv-count");
                    count.pickingMode = PickingMode.Ignore;
                    slot.Add(count);
                }
            }

            var captured = index;
            slot.RegisterCallback<ClickEvent>(_ => OnSlotClicked(captured));
            return slot;
        }

        private VisualElement BuildEquipmentRow(InventoryModel model, string slotName)
        {
            var row = new VisualElement();
            row.AddToClassList("siv-equip-row");
            if (string.Equals(_selectedEquipment, slotName, System.StringComparison.OrdinalIgnoreCase))
            {
                row.AddToClassList("siv-equip-row--selected");
            }

            var label = new Label(slotName);
            label.AddToClassList("siv-equip-slot");
            label.pickingMode = PickingMode.Ignore;
            row.Add(label);

            var itemId = model.GetEquipped(slotName);
            var definition = string.IsNullOrEmpty(itemId) ? null : _bound.Find(itemId);
            var item = new Label(definition != null ? definition.DisplayName : "Empty");
            item.AddToClassList("siv-equip-item");
            if (definition == null)
            {
                item.AddToClassList("siv-equip-item--empty");
            }

            item.pickingMode = PickingMode.Ignore;
            row.Add(item);

            var captured = slotName;
            row.RegisterCallback<ClickEvent>(_ => OnEquipmentClicked(captured));
            return row;
        }

        private void OnSlotClicked(int index)
        {
            var model = _bound != null ? _bound.Model : null;
            if (model == null)
            {
                return;
            }

            if (_moveArmed && _selected >= 0 && string.IsNullOrEmpty(_selectedEquipment))
            {
                _moveArmed = false;
                if (model.Move(_selected, index))
                {
                    _selected = index;
                }

                _dirty = true;
                return;
            }

            SelectSlot(index);
        }

        private void SelectSlot(int index)
        {
            _selected = index;
            _selectedEquipment = string.Empty;
            _moveArmed = false;
            _message.text = string.Empty;
            _dirty = true;
        }

        private void OnEquipmentClicked(string slot)
        {
            _selected = -1;
            _selectedEquipment = slot;
            _moveArmed = false;
            _message.text = string.Empty;
            _dirty = true;
        }

        private void RefreshDetails(InventoryModel model)
        {
            if (!string.IsNullOrEmpty(_selectedEquipment))
            {
                var itemId = model.GetEquipped(_selectedEquipment);
                ShowDetails(string.IsNullOrEmpty(itemId) ? default : new ItemStack(itemId, 1), _selectedEquipment);
                return;
            }

            if (_selected >= 0 && _selected < model.Stacks.Count)
            {
                ShowDetails(model.Stacks[_selected], string.Empty);
                return;
            }

            ShowDetails(default, string.Empty);
        }

        private void ShowDetails(ItemStack stack, string equipmentSlot)
        {
            var definition = stack.IsEmpty || _bound == null ? null : _bound.Find(stack.ItemId);
            var equipped = !string.IsNullOrEmpty(equipmentSlot);

            if (definition == null)
            {
                _name.text = "Nothing selected";
                _meta.text = string.Empty;
                _description.text = "Select an item to see it here.";
                SetShown(_primary, false);
                SetShown(_move, false);
                SetShown(_discard, false);
                return;
            }

            _name.text = definition.DisplayName;
            _meta.text = definition.Rarity + " \u00B7 " + definition.Category + " \u00B7 "
                         + definition.Weight.ToString("0.##", CultureInfo.InvariantCulture) + " kg"
                         + (stack.Count > 1 ? " \u00B7 x" + stack.Count.ToString(CultureInfo.InvariantCulture) : string.Empty);
            _description.text = definition.Description;

            SetShown(_primary, equipped || definition.Equippable);
            _primary.text = equipped ? "Unequip" : "Equip";
            SetShown(_move, !equipped);
            _move.text = _moveArmed ? "Click a slot..." : "Move";
            SetShown(_discard, !equipped);
        }

        private void RunPrimary()
        {
            var model = _bound != null ? _bound.Model : null;
            if (model == null)
            {
                return;
            }

            string reason;
            if (!string.IsNullOrEmpty(_selectedEquipment))
            {
                if (!model.Unequip(_selectedEquipment, out reason))
                {
                    _message.text = reason;
                }
                else
                {
                    _selectedEquipment = string.Empty;
                    _message.text = string.Empty;
                }

                _dirty = true;
                return;
            }

            if (_selected < 0 || _selected >= model.Stacks.Count || model.Stacks[_selected].IsEmpty)
            {
                return;
            }

            var itemId = model.Stacks[_selected].ItemId;
            if (!model.Equip(itemId, out reason))
            {
                _message.text = reason;
            }
            else
            {
                _message.text = string.Empty;
            }

            _dirty = true;
        }

        private void ArmMove()
        {
            if (_selected >= 0)
            {
                _moveArmed = !_moveArmed;
                _dirty = true;
            }
        }

        private void DiscardOne()
        {
            var model = _bound != null ? _bound.Model : null;
            if (model == null || _selected < 0 || _selected >= model.Stacks.Count || model.Stacks[_selected].IsEmpty)
            {
                return;
            }

            model.Remove(model.Stacks[_selected].ItemId, 1);
            _dirty = true;
        }

        private int VisibleSlots(InventoryModel model)
        {
            var wanted = model.HasSlotLimit ? model.SlotCount : Mathf.Max(model.Stacks.Count + 1, _columns * 3);
            return Mathf.CeilToInt(wanted / (float)_columns) * _columns;
        }

        private static string FormatWeight(InventoryModel model)
        {
            var text = model.TotalWeight.ToString("0.##", CultureInfo.InvariantCulture);
            if (model.HasWeightLimit)
            {
                text += " / " + model.MaxWeight.ToString("0.##", CultureInfo.InvariantCulture);
            }

            return text + " kg";
        }

        private static string Initials(string text)
        {
            return string.IsNullOrWhiteSpace(text) ? "?" : text.Trim().Substring(0, 1).ToUpperInvariant();
        }

        private static void SetShown(VisualElement element, bool shown)
        {
            element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static void AddSheet(VisualElement root, StyleSheet sheet)
        {
            if (sheet != null && !root.styleSheets.Contains(sheet))
            {
                root.styleSheets.Add(sheet);
            }
        }

        private PanelSettings CreateFallbackSettings()
        {
            _ownedSettings = ScriptableObject.CreateInstance<PanelSettings>();
            _ownedSettings.name = "Inventory Panel Settings";
            _ownedSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            _ownedSettings.referenceResolution = new Vector2Int(1920, 1080);
            _ownedSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            _ownedSettings.match = 0.5f;
            return _ownedSettings;
        }
    }
}
