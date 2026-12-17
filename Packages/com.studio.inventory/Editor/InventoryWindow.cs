using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.Items;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.InventorySystem
{
    /// <summary>Manages the item database, sets up the player and turns objects into pickups.</summary>
    public sealed class InventoryWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.inventory/Editor/InventoryWindow.uss";

        private bool _addView = true;
        private bool _addSaving = true;
        private string _newName = string.Empty;
        private ItemDefinition _pickupItem;
        private int _pickupCount = 1;
        private string _search = string.Empty;
        private bool _problemsOnly;

        private Label _notice;
        private Label _selectionLabel;
        private Button _setupButton;
        private Button _pickupButton;
        private Label _summary;
        private VisualElement _list;
        private VisualElement _databaseActions;
        private bool _refreshQueued;

        [MenuItem(StudioMenuPaths.Gameplay + "Inventory", false, StudioMenuPriority.Gameplay + 2)]
        public static void Open()
        {
            var window = GetWindow<InventoryWindow>();
            window.titleContent = new GUIContent("Inventory");
            window.minSize = new Vector2(400f, 480f);
            window.Show();
        }

        private void CreateGUI()
        {
            var root = rootVisualElement;
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath);
            if (style != null)
            {
                root.styleSheets.Add(style);
            }

            StudioTheme.Apply(root);

            var page = new ScrollView();
            page.AddToClassList("studio-root");
            root.Add(page);

            page.Add(MakeLabel("Inventory", "studio-title"));
            page.Add(MakeLabel("One inventory for every game: items as assets, a bag limited by slots or weight, equipment and an on-screen view.", "studio-subtitle"));

            _notice = new Label();
            _notice.AddToClassList("sinv-notice");
            page.Add(_notice);

            page.Add(BuildItemsSection());
            page.Add(BuildPlayerSection());
            page.Add(BuildPickupSection());

            UpdateSelectionState();
            Refresh();
        }

        private void OnEnable()
        {
            Selection.selectionChanged += UpdateSelectionState;
        }

        private void OnDisable()
        {
            Selection.selectionChanged -= UpdateSelectionState;
        }

        private void OnProjectChange()
        {
            QueueRefresh();
        }

        private VisualElement BuildItemsSection()
        {
            var section = Section("1. Items");

            var create = new VisualElement();
            create.AddToClassList("sinv-row");
            var nameField = new TextField { value = _newName };
            nameField.AddToClassList("sinv-grow");
            nameField.tooltip = "The name of the new item, for example Iron Sword. The id is made from it.";
            nameField.RegisterValueChangedCallback(evt => _newName = evt.newValue);
            create.Add(nameField);
            create.Add(new Button(() =>
            {
                CreateItem();
                nameField.SetValueWithoutNotify(_newName);
            })
            {
                text = "New item"
            });
            section.Add(create);

            var bar = new VisualElement();
            bar.AddToClassList("sinv-row");
            var search = new ToolbarSearchField();
            search.AddToClassList("sinv-grow");
            search.RegisterValueChangedCallback(evt =>
            {
                _search = evt.newValue ?? string.Empty;
                Refresh();
            });
            bar.Add(search);

            var problems = new Toggle("Problems only") { value = _problemsOnly };
            problems.RegisterValueChangedCallback(evt =>
            {
                _problemsOnly = evt.newValue;
                Refresh();
            });
            bar.Add(problems);
            bar.Add(new Button(Refresh) { text = "Refresh" });
            section.Add(bar);

            _databaseActions = new VisualElement();
            section.Add(_databaseActions);

            _summary = new Label();
            _summary.AddToClassList("sinv-notice");
            section.Add(_summary);

            _list = new VisualElement();
            section.Add(_list);
            return section;
        }

        private VisualElement BuildPlayerSection()
        {
            var section = Section("2. The player");

            _selectionLabel = new Label();
            _selectionLabel.AddToClassList("sinv-notice");
            section.Add(_selectionLabel);

            var viewToggle = new Toggle("Add the inventory screen") { value = _addView };
            viewToggle.RegisterValueChangedCallback(evt => _addView = evt.newValue);
            section.Add(viewToggle);

            if (OptionalTypes.Find(OptionalTypes.SaveState) != null)
            {
                var saveToggle = new Toggle("Save it with the Save System") { value = _addSaving };
                saveToggle.RegisterValueChangedCallback(evt => _addSaving = evt.newValue);
                section.Add(saveToggle);
            }

            _setupButton = new Button(SetUpPlayer) { text = "Set up the selected player" };
            section.Add(_setupButton);
            return section;
        }

        private VisualElement BuildPickupSection()
        {
            var section = Section("3. Pickups");

            if (!PickupFactory.IsAvailable)
            {
                section.Add(MakeLabel("Install the Interaction System from the Module Manager to turn objects into pickups.", "sinv-notice"));
                return section;
            }

            var itemField = new ObjectField("Item") { objectType = typeof(ItemDefinition), allowSceneObjects = false, value = _pickupItem };
            itemField.RegisterValueChangedCallback(evt => _pickupItem = evt.newValue as ItemDefinition);
            section.Add(itemField);

            var countField = new IntegerField("Amount") { value = _pickupCount };
            countField.RegisterValueChangedCallback(evt =>
            {
                _pickupCount = Mathf.Max(1, evt.newValue);
                if (evt.newValue != _pickupCount)
                {
                    countField.SetValueWithoutNotify(_pickupCount);
                }
            });
            section.Add(countField);

            _pickupButton = new Button(MakePickups) { text = "Make the selected objects pickups" };
            section.Add(_pickupButton);
            return section;
        }

        private void CreateItem()
        {
            var name = _newName.Trim();
            if (name.Length == 0)
            {
                _notice.text = "Type a name for the new item first.";
                return;
            }

            var database = InventoryAssets.EnsureDatabase();
            var item = ItemFactory.Create(name, database);
            _newName = string.Empty;
            _notice.text = item != null ? "Created '" + item.DisplayName + "' (id " + item.Id + ")." : "The item could not be created.";
            if (item != null)
            {
                Selection.activeObject = item;
                EditorGUIUtility.PingObject(item);
            }

            Refresh();
        }

        private void SetUpPlayer()
        {
            var result = InventorySetup.Apply(Selection.activeGameObject, _addView, _addSaving);
            _notice.text = result.Message;
            Refresh();
        }

        private void MakePickups()
        {
            var objects = Selection.gameObjects;
            if (objects.Length == 0)
            {
                _notice.text = "Select one or more objects in the scene first.";
                return;
            }

            var messages = new List<string>();
            for (var i = 0; i < objects.Length; i++)
            {
                messages.Add(PickupFactory.MakePickup(objects[i], _pickupItem, _pickupCount));
            }

            _notice.text = string.Join(" ", messages);
        }

        private void UpdateSelectionState()
        {
            if (_selectionLabel == null)
            {
                return;
            }

            var selected = Selection.activeGameObject;
            var inScene = selected != null && selected.scene.IsValid() && !EditorUtility.IsPersistent(selected);
            _selectionLabel.text = inScene
                ? "Selected: " + selected.name
                : "Select the player in the scene (the object that carries things).";
            _setupButton.SetEnabled(inScene);
            if (_pickupButton != null)
            {
                _pickupButton.SetEnabled(Selection.gameObjects.Length > 0);
            }
        }

        private void QueueRefresh()
        {
            if (_refreshQueued || rootVisualElement == null)
            {
                return;
            }

            _refreshQueued = true;
            rootVisualElement.schedule.Execute(() =>
            {
                _refreshQueued = false;
                Refresh();
            }).ExecuteLater(300);
        }

        private void Refresh()
        {
            if (_list == null)
            {
                return;
            }

            _list.Clear();
            _databaseActions.Clear();

            var database = InventoryAssets.FindDatabase();
            if (database == null)
            {
                _summary.text = "The project has no item database yet. It is created with your first item.";
                _list.Add(new StudioEmptyState("No items yet", "Type a name above and press New item."));
                UpdateSelectionState();
                return;
            }

            var items = new List<ItemDefinition>(database.Items);
            var issues = ItemChecks.Evaluate(items);
            var missing = ItemChecks.CountMissing(items);
            var outside = FindOutsideDatabase(database);

            var withProblems = 0;
            foreach (var pair in issues)
            {
                if (ItemChecks.HasProblems(pair.Value))
                {
                    withProblems++;
                }
            }

            var shown = 0;
            var needle = _search.Trim();
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null)
                {
                    continue;
                }

                issues.TryGetValue(item, out var itemIssues);
                itemIssues = itemIssues ?? new List<ItemIssue>();
                if (_problemsOnly && !ItemChecks.HasProblems(itemIssues))
                {
                    continue;
                }

                if (needle.Length > 0
                    && item.DisplayName.IndexOf(needle, System.StringComparison.OrdinalIgnoreCase) < 0
                    && item.Id.IndexOf(needle, System.StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                _list.Add(BuildItem(item, itemIssues));
                shown++;
            }

            if (items.Count == 0)
            {
                _list.Add(new StudioEmptyState("No items yet", "Type a name above and press New item."));
            }
            else if (shown == 0)
            {
                _list.Add(new StudioEmptyState("Nothing to show", "No item matches the search or the filter."));
            }

            var summary = items.Count - missing + " item" + (items.Count - missing == 1 ? string.Empty : "s") + ", " + withProblems + " with problems.";
            if (missing > 0)
            {
                summary += " " + missing + " empty entr" + (missing == 1 ? "y" : "ies") + " in the database.";
            }

            _summary.text = summary;

            if (outside.Count > 0)
            {
                _databaseActions.Add(new Button(() =>
                {
                    var added = ItemFactory.AddToDatabase(database, outside);
                    _notice.text = "Added " + added + " item" + (added == 1 ? string.Empty : "s") + " to the database.";
                    Refresh();
                })
                {
                    text = outside.Count + " item(s) exist in the project but not in the database: add them"
                });
            }

            if (missing > 0)
            {
                _databaseActions.Add(new Button(() =>
                {
                    var removed = ItemFactory.RemoveMissing(database);
                    _notice.text = "Removed " + removed + " empty entr" + (removed == 1 ? "y" : "ies") + ".";
                    Refresh();
                })
                {
                    text = "Remove the " + missing + " empty entries"
                });
            }

            UpdateSelectionState();
        }

        private static List<ItemDefinition> FindOutsideDatabase(ItemDatabase database)
        {
            var outside = new List<ItemDefinition>();
            var all = InventoryAssets.FindAllItems();
            for (var i = 0; i < all.Count; i++)
            {
                if (!database.Contains(all[i]))
                {
                    outside.Add(all[i]);
                }
            }

            return outside;
        }

        private VisualElement BuildItem(ItemDefinition item, List<ItemIssue> issues)
        {
            var wrapper = new VisualElement();

            var row = new VisualElement();
            row.AddToClassList("sinv-item");
            row.RegisterCallback<ClickEvent>(_ => SelectAsset(item));

            var icon = new Image { sprite = item.Icon, scaleMode = ScaleMode.ScaleToFit };
            icon.AddToClassList("sinv-item__icon");
            row.Add(icon);

            var itemName = new Label(item.DisplayName);
            itemName.AddToClassList("sinv-item__name");
            row.Add(itemName);

            var id = new Label(item.Id);
            id.AddToClassList("sinv-item__id");
            row.Add(id);

            var kind = new Label(item.Category.ToString());
            kind.AddToClassList("sinv-item__kind");
            row.Add(kind);

            if (issues.Count > 0)
            {
                var badge = new Label(issues.Count.ToString());
                badge.AddToClassList("sinv-item__badge");
                badge.AddToClassList("sinv-item__badge--" + ItemChecks.Worst(issues).ToString().ToLowerInvariant());
                row.Add(badge);
            }

            wrapper.Add(row);

            for (var i = 0; i < issues.Count; i++)
            {
                var line = new Label("\u2022 " + issues[i].Message);
                line.AddToClassList("sinv-problems");
                wrapper.Add(line);
            }

            return wrapper;
        }

        private static void SelectAsset(ItemDefinition item)
        {
            if (item == null)
            {
                return;
            }

            Selection.activeObject = item;
            EditorGUIUtility.PingObject(item);
        }

        private static VisualElement Section(string title)
        {
            var section = new VisualElement();
            section.AddToClassList("sinv-section");
            section.Add(MakeLabel(title, "sinv-section__title"));
            return section;
        }

        private static Label MakeLabel(string text, string className)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            return label;
        }
    }
}
