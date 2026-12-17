using System;
using System.Collections.Generic;
using System.IO;
using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.Save;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.SaveSystem
{
    /// <summary>
    /// Lists the saves of the project, and lets you duplicate, delete and edit them without entering the game. The
    /// Scene tab lists the Saveable objects of the open scenes and repairs missing or duplicated ids.
    /// </summary>
    public sealed class SaveSystemWindow : EditorWindow
    {
        private const string UxmlPath = "Packages/com.studio.save/Editor/SaveSystemWindow.uxml";
        private const string ActiveTabClass = "save-tab--active";
        private const int MaxEditableCharacters = 200000;
        private const float RowHeight = 42f;

        private Button _savesTab;
        private Button _sceneTab;
        private VisualElement _noticeArea;
        private VisualElement _savesPanel;
        private VisualElement _scenePanel;

        private Label _folderLabel;
        private VisualElement _savesEmpty;
        private ListView _slotList;
        private VisualElement _slotDetails;
        private Label _detailsTitle;
        private Label _detailsStatus;
        private TextField _duplicateField;
        private Foldout _jsonFoldout;
        private Label _jsonMessage;
        private TextField _jsonField;
        private Button _jsonApplyButton;
        private Button _jsonRevertButton;

        private Label _sceneSummary;
        private Button _fixIdsButton;
        private VisualElement _sceneEmpty;
        private ListView _saveableList;

        private SaveService _service;
        private readonly List<SaveSlotInfo> _slots = new List<SaveSlotInfo>();
        private string _selectedSlot;
        private string _originalJson;

        private List<Saveable> _saveables = new List<Saveable>();
        private Dictionary<int, SaveIdProblemKind> _problems = new Dictionary<int, SaveIdProblemKind>();
        private bool _showingScene;
        private bool _sceneRefreshQueued;

        [MenuItem(StudioMenuPaths.Gameplay + "Save System", false, StudioMenuPriority.Gameplay)]
        public static void Open()
        {
            var window = GetWindow<SaveSystemWindow>();
            window.titleContent = new GUIContent("Save System");
            window.minSize = new Vector2(520f, 440f);
            window.Show();
        }

        private void CreateGUI()
        {
            var root = rootVisualElement;
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            if (tree == null)
            {
                root.Add(new HelpBox($"Could not load '{UxmlPath}'.", HelpBoxMessageType.Error));
                return;
            }

            tree.CloneTree(root);
            StudioTheme.Apply(root);

            _savesTab = root.Q<Button>("tab-saves");
            _sceneTab = root.Q<Button>("tab-scene");
            _noticeArea = root.Q<VisualElement>("notice-area");
            _savesPanel = root.Q<VisualElement>("saves-panel");
            _scenePanel = root.Q<VisualElement>("scene-panel");
            _folderLabel = root.Q<Label>("folder-label");
            _savesEmpty = root.Q<VisualElement>("saves-empty");
            _slotList = root.Q<ListView>("slot-list");
            _slotDetails = root.Q<VisualElement>("slot-details");
            _detailsTitle = root.Q<Label>("details-title");
            _detailsStatus = root.Q<Label>("details-status");
            _duplicateField = root.Q<TextField>("duplicate-field");
            _jsonFoldout = root.Q<Foldout>("json-foldout");
            _jsonMessage = root.Q<Label>("json-message");
            _jsonField = root.Q<TextField>("json-field");
            _jsonApplyButton = root.Q<Button>("json-apply-button");
            _jsonRevertButton = root.Q<Button>("json-revert-button");
            _sceneSummary = root.Q<Label>("scene-summary");
            _fixIdsButton = root.Q<Button>("fix-ids-button");
            _sceneEmpty = root.Q<VisualElement>("scene-empty");
            _saveableList = root.Q<ListView>("saveable-list");

            var settingsButton = root.Q<Button>("settings-button");
            var refreshSaves = root.Q<Button>("refresh-saves-button");
            var openFolder = root.Q<Button>("open-folder-button");
            var duplicate = root.Q<Button>("duplicate-button");
            var delete = root.Q<Button>("delete-button");
            var refreshScene = root.Q<Button>("refresh-scene-button");

            if (_savesTab == null || _sceneTab == null || _noticeArea == null || _savesPanel == null || _scenePanel == null
                || _folderLabel == null || _savesEmpty == null || _slotList == null || _slotDetails == null
                || _detailsTitle == null || _detailsStatus == null || _duplicateField == null || _jsonFoldout == null
                || _jsonMessage == null || _jsonField == null || _jsonApplyButton == null || _jsonRevertButton == null
                || _sceneSummary == null || _fixIdsButton == null || _sceneEmpty == null || _saveableList == null
                || settingsButton == null || refreshSaves == null || openFolder == null || duplicate == null
                || delete == null || refreshScene == null)
            {
                // Happens when the UXML and the code are out of sync, for example while scripts are recompiling.
                _slotList = null;
                root.Clear();
                root.Add(new HelpBox("The window layout does not match its code. Close and reopen the window.", HelpBoxMessageType.Error));
                return;
            }

            _slotList.makeItem = () => new SlotRow();
            _slotList.bindItem = (element, index) => ((SlotRow)element).Bind(_slots[index]);
            _slotList.fixedItemHeight = RowHeight;
            _slotList.selectionType = SelectionType.Single;
            _slotList.itemsSource = _slots;
            _slotList.selectionChanged += OnSlotSelected;

            _saveableList.makeItem = () => new SaveableRow();
            _saveableList.bindItem = (element, index) => ((SaveableRow)element).Bind(_saveables[index], ProblemAt(index));
            _saveableList.fixedItemHeight = RowHeight;
            _saveableList.selectionType = SelectionType.Single;
            _saveableList.itemsSource = _saveables;
            _saveableList.selectionChanged += OnSaveableSelected;

            _savesTab.clicked += () => ShowTab(false);
            _sceneTab.clicked += () => ShowTab(true);
            settingsButton.clicked += () => SettingsService.OpenProjectSettings(StudioPaths.SettingsPagePath);
            refreshSaves.clicked += () =>
            {
                ClearNotice();
                RefreshSlots();
            };
            openFolder.clicked += OpenFolder;
            duplicate.clicked += DuplicateSelected;
            delete.clicked += DeleteSelected;
            _jsonFoldout.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue)
                {
                    LoadJson();
                }
            });
            _jsonApplyButton.clicked += ApplyJson;
            _jsonRevertButton.clicked += LoadJson;
            refreshScene.clicked += () =>
            {
                ClearNotice();
                RefreshScene();
            };
            _fixIdsButton.clicked += FixIds;

            _jsonField.SetEnabled(false);
            ShowTab(false);
        }

        private void OnHierarchyChange()
        {
            if (_slotList != null && _showingScene && !_sceneRefreshQueued)
            {
                _sceneRefreshQueued = true;
                rootVisualElement.schedule.Execute(() =>
                {
                    _sceneRefreshQueued = false;
                    if (_showingScene)
                    {
                        RefreshScene();
                    }
                }).StartingIn(250);
            }
        }

        // ---- Tabs and notices ----

        private void ShowTab(bool scene)
        {
            _showingScene = scene;
            _savesPanel.style.display = scene ? DisplayStyle.None : DisplayStyle.Flex;
            _scenePanel.style.display = scene ? DisplayStyle.Flex : DisplayStyle.None;
            _savesTab.EnableInClassList(ActiveTabClass, !scene);
            _sceneTab.EnableInClassList(ActiveTabClass, scene);
            ClearNotice();

            if (scene)
            {
                RefreshScene();
            }
            else
            {
                RefreshSlots();
            }
        }

        private void ClearNotice()
        {
            _noticeArea.Clear();
        }

        private void SetNotice(string message, HelpBoxMessageType type)
        {
            _noticeArea.Clear();
            _noticeArea.Add(new HelpBox(message, type));
        }

        // ---- Saves tab ----

        private void RefreshSlots()
        {
            var settings = SaveSettingsAsset.Find();
            _service = SaveServiceFactory.Create(settings, null);
            _folderLabel.text = SaveServiceFactory.FolderFor(settings);

            _slots.Clear();
            try
            {
                _slots.AddRange(_service.ListSlots());
            }
            catch (Exception exception)
            {
                SetNotice("The saves could not be listed: " + exception.Message, HelpBoxMessageType.Error);
            }

            _slotList.Rebuild();

            var index = _slots.FindIndex(slot => slot.Id == _selectedSlot);
            if (index >= 0)
            {
                _slotList.SetSelectionWithoutNotify(new[] { index });
                ShowDetails(_slots[index]);
            }
            else
            {
                _selectedSlot = null;
                _slotList.ClearSelection();
                _slotDetails.style.display = DisplayStyle.None;
            }

            _savesEmpty.Clear();
            if (_slots.Count == 0)
            {
                _savesEmpty.Add(new StudioEmptyState(
                    "No saves yet",
                    "Saves appear here after the game calls StudioSave.Save, or the Debug Console command 'save'."));
            }

            _slotList.style.display = _slots.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void OnSlotSelected(IEnumerable<object> selection)
        {
            foreach (var item in selection)
            {
                if (item is SaveSlotInfo info)
                {
                    ClearNotice();
                    ShowDetails(info);
                    return;
                }
            }
        }

        private void ShowDetails(SaveSlotInfo info)
        {
            _selectedSlot = info.Id;
            _slotDetails.style.display = DisplayStyle.Flex;
            _detailsTitle.text = $"Slot '{info.Id}'";
            _detailsStatus.text = DescribeSlot(info);
            _duplicateField.SetValueWithoutNotify(info.Id + "_copy");

            if (_jsonFoldout.value)
            {
                LoadJson();
            }
            else
            {
                ClearJson();
            }
        }

        private static string DescribeSlot(SaveSlotInfo info)
        {
            var text = $"{SaveFormat.Date(info.SavedAtUtc)} - played {SaveFormat.PlayTime(info.PlayTimeSeconds)} - "
                       + $"data version {info.DataVersion} - {SaveFormat.Size(info.SizeBytes)}";
            if (!string.IsNullOrEmpty(info.Scene))
            {
                text += " - scene " + info.Scene;
            }

            if (info.HasBackup)
            {
                text += " - has a backup";
            }

            return info.Status == SaveSlotStatus.Ok ? text : text + "\n" + info.Error;
        }

        private void OpenFolder()
        {
            var folder = _folderLabel.text;
            if (Directory.Exists(folder))
            {
                EditorUtility.RevealInFinder(folder);
            }
            else
            {
                SetNotice("The saves folder does not exist yet: nothing has been saved.", HelpBoxMessageType.Info);
            }
        }

        private void DuplicateSelected()
        {
            if (_selectedSlot == null)
            {
                return;
            }

            var target = _duplicateField.value?.Trim();
            if (!SaveSlotId.IsValid(target, out var error))
            {
                SetNotice(error, HelpBoxMessageType.Warning);
                return;
            }

            if (_service.Exists(target))
            {
                SetNotice($"The slot '{target}' already exists. Pick another name, or delete it first.", HelpBoxMessageType.Warning);
                return;
            }

            var result = _service.Duplicate(_selectedSlot, target);
            if (result.Success)
            {
                _selectedSlot = target;
                RefreshSlots();
                SetNotice($"Duplicated into '{target}'.", HelpBoxMessageType.Info);
            }
            else
            {
                SetNotice(result.Message, HelpBoxMessageType.Error);
            }
        }

        private void DeleteSelected()
        {
            if (_selectedSlot == null)
            {
                return;
            }

            var slot = _selectedSlot;
            var confirmed = EditorUtility.DisplayDialog(
                "Delete save",
                $"Delete the slot '{slot}' and its backup? This cannot be undone.",
                "Delete",
                "Cancel");
            if (!confirmed)
            {
                return;
            }

            if (_service.Delete(slot))
            {
                _selectedSlot = null;
                RefreshSlots();
                SetNotice($"Deleted '{slot}'.", HelpBoxMessageType.Info);
            }
            else
            {
                SetNotice($"'{slot}' could not be deleted.", HelpBoxMessageType.Error);
            }
        }

        private void ClearJson()
        {
            _originalJson = null;
            _jsonField.SetValueWithoutNotify(string.Empty);
            _jsonField.SetEnabled(false);
            _jsonApplyButton.SetEnabled(false);
            _jsonRevertButton.SetEnabled(false);
            _jsonMessage.text = string.Empty;
        }

        private void LoadJson()
        {
            ClearJson();
            if (_selectedSlot == null)
            {
                return;
            }

            if (!_service.TryReadFile(_selectedSlot, out var file, out var usedBackup, out var error))
            {
                _jsonMessage.text = "This save cannot be edited here: " + error;
                return;
            }

            var json = JsonUtility.ToJson(file, true);
            if (json.Length > MaxEditableCharacters)
            {
                _jsonMessage.text = "This save is too large to edit here. Open the folder and edit the file instead.";
                return;
            }

            _originalJson = json;
            _jsonField.SetValueWithoutNotify(json);
            _jsonField.SetEnabled(true);
            _jsonApplyButton.SetEnabled(true);
            _jsonRevertButton.SetEnabled(true);
            _jsonMessage.text = usedBackup
                ? "The main file is damaged, so this is its backup. Applying writes it back as the main file."
                : "Edits are checked and read back before they replace the file; the old file is kept as a backup.";
        }

        private void ApplyJson()
        {
            if (_selectedSlot == null || _originalJson == null)
            {
                return;
            }

            SaveFile edited;
            try
            {
                edited = JsonUtility.FromJson<SaveFile>(_jsonField.value);
            }
            catch (Exception exception)
            {
                SetNotice("The JSON is not valid: " + exception.Message, HelpBoxMessageType.Error);
                return;
            }

            if (edited == null)
            {
                SetNotice("The JSON is empty.", HelpBoxMessageType.Error);
                return;
            }

            edited.Normalize();
            if (edited.Format < 1 || edited.Format > SaveFile.CurrentFormat)
            {
                SetNotice($"'Format' must be between 1 and {SaveFile.CurrentFormat}.", HelpBoxMessageType.Error);
                return;
            }

            var confirmed = EditorUtility.DisplayDialog(
                "Apply changes",
                $"Replace the slot '{_selectedSlot}' with the edited JSON? The current file is kept as a backup.",
                "Apply",
                "Cancel");
            if (!confirmed)
            {
                return;
            }

            var result = _service.WriteFile(_selectedSlot, edited);
            if (result.Success)
            {
                RefreshSlots();
                SetNotice($"Saved the changes to '{_selectedSlot}'.", HelpBoxMessageType.Info);
            }
            else
            {
                SetNotice(result.Message, HelpBoxMessageType.Error);
            }
        }

        // ---- Scene tab ----

        private SaveIdProblemKind? ProblemAt(int index)
        {
            return _problems.TryGetValue(index, out var kind) ? kind : (SaveIdProblemKind?)null;
        }

        private void RefreshScene()
        {
            _saveables = SaveSceneTools.FindInOpenScenes();
            _problems = SaveSceneTools.FindProblems(_saveables);
            SaveSceneTools.Count(_saveables, out var missing, out var duplicates);

            _saveableList.itemsSource = _saveables;
            _saveableList.Rebuild();

            _sceneEmpty.Clear();
            if (_saveables.Count == 0)
            {
                _sceneEmpty.Add(new StudioEmptyState(
                    "No saveable objects",
                    "Add the Saveable component (Studio > Save > Saveable) to the objects that must be saved, and a state component such as Saveable Transform."));
            }

            _saveableList.style.display = _saveables.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;

            var problems = missing + duplicates;
            _sceneSummary.text = problems == 0
                ? $"{_saveables.Count} saveable object(s), all with a unique id."
                : $"{_saveables.Count} saveable object(s): {missing} without an id, {duplicates} sharing an id.";
            _fixIdsButton.SetEnabled(problems > 0 && !EditorApplication.isPlayingOrWillChangePlaymode);
        }

        private void OnSaveableSelected(IEnumerable<object> selection)
        {
            foreach (var item in selection)
            {
                if (item is Saveable saveable && saveable != null)
                {
                    Selection.activeGameObject = saveable.gameObject;
                    EditorGUIUtility.PingObject(saveable.gameObject);
                    return;
                }
            }
        }

        private void FixIds()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            SaveSceneTools.Count(_saveables, out var missing, out var duplicates);
            if (duplicates > 0)
            {
                var confirmed = EditorUtility.DisplayDialog(
                    "Fix ids",
                    $"{duplicates} object(s) share an id with another one. They will get a new id, so saves that already contain them will not find them. Continue?",
                    "Fix ids",
                    "Cancel");
                if (!confirmed)
                {
                    return;
                }
            }

            var changed = SaveSceneTools.FixIds(_saveables);
            RefreshScene();
            SetNotice($"Gave a new id to {changed} object(s). Save the scene to keep them.", HelpBoxMessageType.Info);
        }

        // ---- Rows ----

        private sealed class SlotRow : VisualElement
        {
            private readonly Label _title = new Label();
            private readonly Label _detail = new Label();
            private readonly Label _status = new Label();

            public SlotRow()
            {
                AddToClassList("save-row");
                var main = new VisualElement();
                main.AddToClassList("save-row__main");
                _title.AddToClassList("save-row__title");
                _detail.AddToClassList("save-row__detail");
                _status.AddToClassList("save-row__status");
                main.Add(_title);
                main.Add(_detail);
                Add(main);
                Add(_status);
            }

            public void Bind(SaveSlotInfo info)
            {
                _title.text = string.IsNullOrEmpty(info.Label) ? info.Id : $"{info.Id} - {info.Label}";
                _detail.text = $"{SaveFormat.Date(info.SavedAtUtc)} - {SaveFormat.PlayTime(info.PlayTimeSeconds)} played - {SaveFormat.Size(info.SizeBytes)}";

                _status.RemoveFromClassList("save-status--ok");
                _status.RemoveFromClassList("save-status--warning");
                _status.RemoveFromClassList("save-status--error");
                switch (info.Status)
                {
                    case SaveSlotStatus.Ok:
                        _status.text = "OK";
                        _status.AddToClassList("save-status--ok");
                        break;
                    case SaveSlotStatus.Encrypted:
                        _status.text = "Encrypted";
                        _status.AddToClassList("save-status--warning");
                        break;
                    case SaveSlotStatus.NewerVersion:
                        _status.text = "Newer version";
                        _status.AddToClassList("save-status--warning");
                        break;
                    default:
                        _status.text = "Damaged";
                        _status.AddToClassList("save-status--error");
                        break;
                }
            }
        }

        private sealed class SaveableRow : VisualElement
        {
            private readonly Label _title = new Label();
            private readonly Label _detail = new Label();
            private readonly Label _status = new Label();

            public SaveableRow()
            {
                AddToClassList("save-row");
                var main = new VisualElement();
                main.AddToClassList("save-row__main");
                _title.AddToClassList("save-row__title");
                _detail.AddToClassList("save-row__detail");
                _status.AddToClassList("save-row__status");
                main.Add(_title);
                main.Add(_detail);
                Add(main);
                Add(_status);
            }

            public void Bind(Saveable saveable, SaveIdProblemKind? problem)
            {
                _status.RemoveFromClassList("save-status--ok");
                _status.RemoveFromClassList("save-status--error");

                if (saveable == null)
                {
                    _title.text = "(destroyed)";
                    _detail.text = string.Empty;
                    _status.text = string.Empty;
                    return;
                }

                _title.text = saveable.name;
                _detail.text = $"{saveable.gameObject.scene.name} - {SaveSceneTools.HierarchyPath(saveable.transform)}";
                if (problem == null)
                {
                    _status.text = "OK";
                    _status.AddToClassList("save-status--ok");
                }
                else
                {
                    _status.text = problem == SaveIdProblemKind.Missing ? "No id" : "Duplicate id";
                    _status.AddToClassList("save-status--error");
                }
            }
        }
    }
}
