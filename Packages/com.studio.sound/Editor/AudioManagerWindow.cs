using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.Sound;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.SoundEvents
{
    /// <summary>
    /// Lists the project's Sound Events, lets you audition and edit them without entering Play Mode, creates them from
    /// selected clips and validates their import settings.
    /// </summary>
    public sealed class AudioManagerWindow : EditorWindow
    {
        private const string UxmlPath = "Packages/com.studio.sound/Editor/AudioManager.uxml";
        private const string AllBuses = "All buses";
        private const float RowHeight = 40f;

        private Button _eventsTab;
        private Button _problemsTab;
        private Button _createButton;
        private Button _validateButton;
        private Button _fixAllButton;
        private Button _playButton;
        private Button _playFiveButton;
        private Button _stopButton;
        private VisualElement _noticeArea;
        private VisualElement _eventsPanel;
        private VisualElement _problemsPanel;
        private VisualElement _problemsEmpty;
        private VisualElement _mixerArea;
        private ScrollView _inspectorArea;
        private ListView _eventList;
        private ListView _problemList;
        private DropdownField _busFilter;
        private Label _selectedLabel;
        private string _query = string.Empty;

        private List<SoundEvent> _events = new List<SoundEvent>();
        private readonly List<SoundEvent> _visible = new List<SoundEvent>();
        private List<SoundIssue> _issues = new List<SoundIssue>();
        private SoundEvent _selected;
        private bool _showProblems;
        private bool _validated;
        private string _notice;
        private bool _noticeIsError;

        [MenuItem(StudioMenuPaths.Audio + "Audio Manager", false, StudioMenuPriority.Audio)]
        public static void Open()
        {
            var window = GetWindow<AudioManagerWindow>();
            window.titleContent = new GUIContent("Audio Manager");
            window.minSize = new Vector2(620f, 420f);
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

            _eventsTab = root.Q<Button>("events-tab");
            _problemsTab = root.Q<Button>("problems-tab");
            _createButton = root.Q<Button>("create-button");
            _validateButton = root.Q<Button>("validate-button");
            _fixAllButton = root.Q<Button>("fix-all-button");
            _playButton = root.Q<Button>("play-button");
            _playFiveButton = root.Q<Button>("play-five-button");
            _stopButton = root.Q<Button>("stop-button");
            _noticeArea = root.Q<VisualElement>("notice-area");
            _eventsPanel = root.Q<VisualElement>("events-panel");
            _problemsPanel = root.Q<VisualElement>("problems-panel");
            _problemsEmpty = root.Q<VisualElement>("problems-empty");
            _mixerArea = root.Q<VisualElement>("mixer-area");
            _inspectorArea = root.Q<ScrollView>("inspector-area");
            _eventList = root.Q<ListView>("event-list");
            _problemList = root.Q<ListView>("problem-list");
            _busFilter = root.Q<DropdownField>("bus-filter");
            _selectedLabel = root.Q<Label>("selected-label");
            var settingsButton = root.Q<Button>("settings-button");
            var searchField = root.Q<ToolbarSearchField>("search-field");

            if (_eventsTab == null || _problemsTab == null || _createButton == null || _validateButton == null
                || _fixAllButton == null || _playButton == null || _playFiveButton == null || _stopButton == null
                || _noticeArea == null || _eventsPanel == null || _problemsPanel == null || _problemsEmpty == null
                || _mixerArea == null || _inspectorArea == null || _eventList == null || _problemList == null
                || _busFilter == null || _selectedLabel == null || settingsButton == null || searchField == null)
            {
                // Happens when the UXML and the code are out of sync, for example while scripts are recompiling.
                _eventsTab = null;
                root.Clear();
                root.Add(new HelpBox("The window layout does not match its code. Close and reopen the window.", HelpBoxMessageType.Error));
                return;
            }

            _eventList.makeItem = MakeEventRow;
            _eventList.bindItem = BindEventRow;
            _eventList.fixedItemHeight = RowHeight;
            _eventList.selectionType = SelectionType.Single;
            _eventList.itemsSource = _visible;
            _eventList.selectionChanged += OnEventSelected;

            _problemList.makeItem = MakeProblemRow;
            _problemList.bindItem = BindProblemRow;
            _problemList.fixedItemHeight = RowHeight;
            _problemList.selectionType = SelectionType.None;
            _problemList.itemsSource = _issues;

            var busChoices = new List<string> { AllBuses };
            foreach (SoundBus bus in System.Enum.GetValues(typeof(SoundBus)))
            {
                busChoices.Add(SoundBusInfo.DisplayName(bus));
            }

            _busFilter.choices = busChoices;
            _busFilter.SetValueWithoutNotify(AllBuses);
            _busFilter.RegisterValueChangedCallback(_ => RefreshVisible());
            searchField.RegisterValueChangedCallback(evt =>
            {
                _query = evt.newValue ?? string.Empty;
                RefreshVisible();
            });

            _eventsTab.clicked += () => ShowTab(false);
            _problemsTab.clicked += () => ShowTab(true);
            _createButton.clicked += CreateFromSelection;
            _validateButton.clicked += Validate;
            _fixAllButton.clicked += FixAll;
            _playButton.clicked += () => SoundPreview.Play(_selected, 1);
            _playFiveButton.clicked += () => SoundPreview.Play(_selected, 5);
            _stopButton.clicked += SoundPreview.Stop;
            settingsButton.clicked += () => SettingsService.OpenProjectSettings(StudioPaths.SettingsPagePath);

            BuildMixer();
            RefreshEvents();
            ShowTab(false);
        }

        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            SoundPreview.Stop();
        }

        private void OnFocus()
        {
            // Assets may have been created or deleted while the window was in the background.
            // Only rebuild when the set of events changed, so clicking into the window never resets the inspector.
            if (_eventsTab != null && !SameEvents(SoundEventCatalog.FindAll(), _events))
            {
                _validated = false;
                RefreshEvents();
            }
        }

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (_eventsTab != null && (change == PlayModeStateChange.EnteredPlayMode || change == PlayModeStateChange.EnteredEditMode))
            {
                BuildMixer();
            }
        }

        // ---- Tabs ----

        private void ShowTab(bool problems)
        {
            _showProblems = problems;
            SoundPreview.Stop();

            SetVisible(_eventsPanel, !problems);
            SetVisible(_problemsPanel, problems);
            _createButton.style.display = problems ? DisplayStyle.None : DisplayStyle.Flex;

            SetActive(_eventsTab, !problems);
            SetActive(_problemsTab, problems);

            if (problems)
            {
                if (!_validated)
                {
                    Validate();
                    return;
                }

                RefreshProblems();
            }

            RefreshNotice();
        }

        private static void SetActive(Button tab, bool active)
        {
            if (active)
            {
                tab.AddToClassList("audio-tab--active");
            }
            else
            {
                tab.RemoveFromClassList("audio-tab--active");
            }
        }

        // ---- Sound Events ----

        private static bool SameEvents(List<SoundEvent> a, List<SoundEvent> b)
        {
            if (a.Count != b.Count)
            {
                return false;
            }

            for (var i = 0; i < a.Count; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        private void RefreshEvents()
        {
            _events = SoundEventCatalog.FindAll();

            // Keep the selection when the asset still exists.
            if (_selected != null && !_events.Contains(_selected))
            {
                _selected = null;
            }

            RefreshVisible();
            RefreshDetail();
        }

        private void RefreshVisible()
        {
            _visible.Clear();
            var busIndex = _busFilter.index - 1;

            foreach (var soundEvent in _events)
            {
                if (busIndex >= 0 && (int)soundEvent.Bus != busIndex)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(_query) && soundEvent.name.IndexOf(_query, System.StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                _visible.Add(soundEvent);
            }

            _eventList.Rebuild();

            var selectedIndex = _selected != null ? _visible.IndexOf(_selected) : -1;
            if (selectedIndex >= 0)
            {
                _eventList.SetSelectionWithoutNotify(new[] { selectedIndex });
            }
        }

        private void OnEventSelected(IEnumerable<object> selection)
        {
            SoundEvent chosen = null;
            foreach (var item in selection)
            {
                chosen = item as SoundEvent;
            }

            // Rebuilding the list can report an empty selection; ignore it so the detail panel keeps its event.
            if (chosen == null || chosen == _selected)
            {
                return;
            }

            SoundPreview.Stop();
            _selected = chosen;
            RefreshDetail();
        }

        private void RefreshDetail()
        {
            _inspectorArea.Clear();
            var hasSelection = _selected != null;

            _playButton.SetEnabled(hasSelection);
            _playFiveButton.SetEnabled(hasSelection);
            _stopButton.SetEnabled(hasSelection);

            if (hasSelection)
            {
                _selectedLabel.text = _selected.name;
                _inspectorArea.Add(new InspectorElement(_selected));
                return;
            }

            _selectedLabel.text = string.Empty;
            _inspectorArea.Add(_events.Count == 0
                ? new StudioEmptyState(
                    "No Sound Events yet",
                    "Select audio clips in the Project window and press 'New from selected clips'. Variations such as footstep_01 and footstep_02 end up in one event.")
                : new StudioEmptyState("Select a Sound Event", "Pick one from the list to audition it and edit its volume, pitch and bus."));
        }

        private static VisualElement MakeEventRow()
        {
            var row = new VisualElement();
            row.AddToClassList("audio-row");

            var text = new VisualElement();
            text.AddToClassList("audio-row__text");
            var name = new Label { name = "name" };
            name.AddToClassList("audio-row__name");
            var meta = new Label { name = "meta" };
            meta.AddToClassList("audio-row__meta");
            text.Add(name);
            text.Add(meta);
            row.Add(text);
            return row;
        }

        private void BindEventRow(VisualElement row, int index)
        {
            if (index < 0 || index >= _visible.Count)
            {
                return;
            }

            var soundEvent = _visible[index];
            row.Q<Label>("name").text = soundEvent.name;

            var clipCount = 0;
            foreach (var clip in soundEvent.Clips)
            {
                if (clip != null)
                {
                    clipCount++;
                }
            }

            var meta = row.Q<Label>("meta");
            meta.text = $"{SoundBusInfo.DisplayName(soundEvent.Bus)}  -  {clipCount} clip(s)" + (soundEvent.Loop ? "  -  loop" : string.Empty);
            meta.tooltip = AssetDatabase.GetAssetPath(soundEvent);
        }

        private void CreateFromSelection()
        {
            var created = SoundEventFactory.CreateFromSelection();
            if (created.Count == 0)
            {
                _notice = "Select one or more audio clips in the Project window first.";
                _noticeIsError = false;
                RefreshNotice();
                return;
            }

            _notice = $"Created {created.Count} Sound Event(s) next to their clips.";
            _noticeIsError = false;
            _validated = false;
            _selected = created[0];
            RefreshEvents();
            RefreshNotice();
            EditorGUIUtility.PingObject(_selected);
        }

        // ---- Live mixer ----

        private void BuildMixer()
        {
            _mixerArea.Clear();
            var playing = Application.isPlaying;

            _mixerArea.Add(new Label(playing
                ? "Changes the volumes of the running game. They are not saved unless the game calls StudioAudio.SaveVolumes()."
                : "Enter Play Mode to balance the buses while the game runs."));

            _mixerArea.Add(MakeMixerRow("Master", StudioAudio.GetMasterVolume(), StudioAudio.SetMasterVolume));
            foreach (SoundBus bus in System.Enum.GetValues(typeof(SoundBus)))
            {
                var current = bus;
                _mixerArea.Add(MakeMixerRow(SoundBusInfo.DisplayName(bus), StudioAudio.GetBusVolume(bus), value => StudioAudio.SetBusVolume(current, value)));
            }

            _mixerArea.SetEnabled(playing);
        }

        private static VisualElement MakeMixerRow(string label, float value, System.Action<float> onChanged)
        {
            var row = new VisualElement();
            row.AddToClassList("audio-mixer-row");

            var slider = new Slider(label, 0f, 1f) { showInputField = true };
            slider.SetValueWithoutNotify(value);
            slider.RegisterValueChangedCallback(evt => onChanged(evt.newValue));
            row.Add(slider);
            return row;
        }

        // ---- Problems ----

        private void Validate()
        {
            _events = SoundEventCatalog.FindAll();
            _issues = SoundValidator.Validate(SoundEventCatalog.DescribeAll(_events));
            _validated = true;
            RefreshProblems();
            RefreshNotice();
        }

        private void RefreshProblems()
        {
            var errors = 0;
            var warnings = 0;
            var fixable = 0;
            foreach (var issue in _issues)
            {
                if (issue.Severity == SoundSeverity.Error)
                {
                    errors++;
                }
                else if (issue.Severity == SoundSeverity.Warning)
                {
                    warnings++;
                }

                if (issue.IsFixable)
                {
                    fixable++;
                }
            }

            _problemsTab.text = _issues.Count == 0 ? "Problems" : $"Problems ({_issues.Count})";
            _fixAllButton.text = $"Fix all ({fixable})";
            _fixAllButton.SetEnabled(fixable > 0);

            _problemsEmpty.Clear();
            var hasIssues = _issues.Count > 0;
            SetVisible(_problemsEmpty, !hasIssues);
            SetVisible(_problemList, hasIssues);

            if (!hasIssues)
            {
                _problemsEmpty.Add(_events.Count == 0
                    ? new StudioEmptyState("Nothing to check", "There are no Sound Events in the project yet.")
                    : new StudioEmptyState("No problems found", $"{_events.Count} Sound Event(s) were checked and all of them look right."));
                return;
            }

            _problemList.itemsSource = _issues;
            _problemList.Rebuild();
        }

        private VisualElement MakeProblemRow()
        {
            var row = new VisualElement();
            row.AddToClassList("audio-row");

            var severity = new Label { name = "severity" };
            severity.AddToClassList("audio-problem__severity");
            row.Add(severity);

            var text = new VisualElement();
            text.AddToClassList("audio-row__text");
            var name = new Label { name = "name" };
            name.AddToClassList("audio-row__name");
            var message = new Label { name = "message" };
            message.AddToClassList("audio-row__meta");
            text.Add(name);
            text.Add(message);
            row.Add(text);

            row.Add(new Button { name = "fix", text = "Fix" });

            row.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.target is Button)
                {
                    return;
                }

                var issue = row.userData as SoundIssue;
                if (issue != null)
                {
                    PingEvent(issue);
                }
            });

            return row;
        }

        private void BindProblemRow(VisualElement row, int index)
        {
            if (index < 0 || index >= _issues.Count)
            {
                return;
            }

            var issue = _issues[index];
            row.userData = issue;

            var severity = row.Q<Label>("severity");
            severity.text = issue.Severity.ToString();
            severity.RemoveFromClassList("audio-problem__severity--error");
            severity.RemoveFromClassList("audio-problem__severity--warning");
            severity.RemoveFromClassList("audio-problem__severity--info");
            severity.AddToClassList("audio-problem__severity--" + issue.Severity.ToString().ToLowerInvariant());

            row.Q<Label>("name").text = issue.EventName;
            var message = row.Q<Label>("message");
            message.text = issue.Message;
            message.tooltip = issue.Message;

            var fix = row.Q<Button>("fix");
            SetVisible(fix, issue.IsFixable);
            fix.tooltip = issue.IsFixable ? DescribeFix(issue) : string.Empty;
            fix.clickable = new Clickable(() => ApplyFixes(new[] { issue }));
        }

        private static string DescribeFix(SoundIssue issue)
        {
            switch (issue.Fix)
            {
                case SoundFixKind.ForceToMono:
                    return $"Turns on Force To Mono in the import settings of '{issue.ClipPath}' and reimports it.";
                case SoundFixKind.SetStreaming:
                    return $"Sets the load type of '{issue.ClipPath}' to Streaming and reimports it.";
                case SoundFixKind.SetCompressedInMemory:
                    return $"Sets the load type of '{issue.ClipPath}' to Compressed In Memory and reimports it.";
                default:
                    return string.Empty;
            }
        }

        private static void PingEvent(SoundIssue issue)
        {
            var asset = AssetDatabase.LoadAssetAtPath<SoundEvent>(issue.EventPath);
            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
        }

        private void FixAll()
        {
            var fixable = new List<SoundIssue>();
            var clips = new HashSet<string>();
            foreach (var issue in _issues)
            {
                if (issue.IsFixable)
                {
                    fixable.Add(issue);
                    clips.Add(issue.ClipPath + "|" + issue.Fix);
                }
            }

            if (fixable.Count == 0)
            {
                return;
            }

            var confirmed = EditorUtility.DisplayDialog(
                "Fix all",
                $"Change the import settings of {clips.Count} clip(s) to fix {fixable.Count} problem(s)?\n\n" +
                "The clips are reimported. These changes cannot be undone with Undo.",
                "Fix all",
                "Cancel");

            if (confirmed)
            {
                ApplyFixes(fixable);
            }
        }

        private void ApplyFixes(IEnumerable<SoundIssue> issues)
        {
            var result = SoundFixer.Apply(issues, new UnitySoundFixOperations());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            _noticeIsError = result.Errors.Count > 0;
            _notice = $"{result.Applied} fix(es) applied.";
            if (_noticeIsError)
            {
                _notice += "\n" + string.Join("\n", result.Errors);
            }

            StudioLog.Info("Audio Manager. " + _notice);
            Validate();
        }

        // ---- Shared ----

        private void RefreshNotice()
        {
            _noticeArea.Clear();
            if (!string.IsNullOrEmpty(_notice))
            {
                var box = new HelpBox(_notice, _noticeIsError ? HelpBoxMessageType.Error : HelpBoxMessageType.Info);
                box.style.marginBottom = 4f;
                _noticeArea.Add(box);
            }
        }

        private static void SetVisible(VisualElement element, bool visible)
        {
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
