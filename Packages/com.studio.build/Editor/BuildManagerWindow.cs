using System.Collections.Generic;
using System.IO;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>Pick a profile, check the version and build. The last results are shown below.</summary>
    public sealed class BuildManagerWindow : EditorWindow
    {
        private const string UxmlPath = "Packages/com.studio.build/Editor/BuildManager.uxml";

        [SerializeField]
        private int _selectedIndex;

        private DropdownField _profileDropdown;
        private Button _duplicateButton;
        private Button _deleteButton;
        private Button _bumpPatchButton;
        private Button _bumpMinorButton;
        private Button _bumpMajorButton;
        private Button _buildButton;
        private Button _openFolderButton;
        private Label _versionLabel;
        private Label _platformNote;
        private VisualElement _profileFields;
        private VisualElement _scenesField;
        private VisualElement _resultArea;
        private VisualElement _historyList;
        private SerializedObject _serialized;
        private bool _building;

        [MenuItem(StudioMenuPaths.BuildDeploy + "Build Manager", false, StudioMenuPriority.BuildDeploy)]
        public static void Open()
        {
            var window = GetWindow<BuildManagerWindow>();
            window.titleContent = new GUIContent("Build Manager");
            window.minSize = new Vector2(460f, 420f);
            window.Show();
        }

        private static BuildManagerSettings Settings => BuildManagerSettings.instance;

        private StudioBuildProfile SelectedProfile
        {
            get
            {
                var profiles = Settings.Profiles;
                return _selectedIndex >= 0 && _selectedIndex < profiles.Count ? profiles[_selectedIndex] : null;
            }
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

            _profileDropdown = root.Q<DropdownField>("profile-dropdown");
            var newButton = root.Q<Button>("new-button");
            _duplicateButton = root.Q<Button>("duplicate-button");
            _deleteButton = root.Q<Button>("delete-button");
            _versionLabel = root.Q<Label>("version-label");
            _bumpPatchButton = root.Q<Button>("bump-patch-button");
            _bumpMinorButton = root.Q<Button>("bump-minor-button");
            _bumpMajorButton = root.Q<Button>("bump-major-button");
            _profileFields = root.Q<VisualElement>("profile-fields");
            _platformNote = root.Q<Label>("platform-note");
            _buildButton = root.Q<Button>("build-button");
            _openFolderButton = root.Q<Button>("open-folder-button");
            var settingsButton = root.Q<Button>("settings-button");
            _resultArea = root.Q<VisualElement>("result-area");
            _historyList = root.Q<VisualElement>("history-list");

            if (_profileDropdown == null || newButton == null || _duplicateButton == null || _deleteButton == null
                || _versionLabel == null || _bumpPatchButton == null || _bumpMinorButton == null || _bumpMajorButton == null
                || _profileFields == null || _platformNote == null || _buildButton == null || _openFolderButton == null
                || settingsButton == null || _resultArea == null || _historyList == null)
            {
                // Happens when the UXML and the code are out of sync, for example while scripts are recompiling.
                _profileDropdown = null;
                root.Clear();
                root.Add(new HelpBox("The window layout does not match its code. Close and reopen the window.", HelpBoxMessageType.Error));
                return;
            }

            _profileDropdown.RegisterValueChangedCallback(_ =>
            {
                _selectedIndex = _profileDropdown.index;
                RefreshProfile();
            });
            newButton.clicked += () =>
            {
                Settings.CreateProfile();
                _selectedIndex = Settings.Profiles.Count - 1;
                RefreshAll();
            };
            _duplicateButton.clicked += DuplicateSelected;
            _deleteButton.clicked += DeleteSelected;
            _bumpPatchButton.clicked += () => Bump(version => version.BumpPatch());
            _bumpMinorButton.clicked += () => Bump(version => version.BumpMinor());
            _bumpMajorButton.clicked += () => Bump(version => version.BumpMajor());
            _buildButton.clicked += StartBuild;
            _openFolderButton.clicked += RevealLastBuild;
            settingsButton.clicked += () => SettingsService.OpenProjectSettings(StudioPaths.SettingsPagePath);

            RefreshAll();
        }

        // ---- Actions ----

        private void DuplicateSelected()
        {
            var profile = SelectedProfile;
            if (profile == null)
            {
                return;
            }

            Settings.DuplicateProfile(profile);
            _selectedIndex = Settings.Profiles.Count - 1;
            RefreshAll();
        }

        private void DeleteSelected()
        {
            var profile = SelectedProfile;
            if (profile == null)
            {
                return;
            }

            var confirmed = EditorUtility.DisplayDialog(
                "Delete profile",
                $"Delete the build profile '{profile.Name}'? This cannot be undone.",
                "Delete",
                "Cancel");
            if (!confirmed)
            {
                return;
            }

            Settings.RemoveProfile(profile);
            _selectedIndex = Mathf.Clamp(_selectedIndex, 0, Mathf.Max(0, Settings.Profiles.Count - 1));
            RefreshAll();
        }

        private void Bump(System.Func<BuildVersion, BuildVersion> bump)
        {
            if (BuildVersion.TryParse(PlayerSettings.bundleVersion, out var version))
            {
                PlayerSettings.bundleVersion = bump(version).ToString();
                RefreshVersion();
            }
        }

        private void StartBuild()
        {
            if (_building || SelectedProfile == null)
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var profileName = SelectedProfile.Name;
            _building = true;
            UpdateButtons();

            // Let the window repaint with the disabled button before the editor blocks on the build.
            EditorApplication.delayCall += () =>
            {
                try
                {
                    var profile = Settings.FindProfile(profileName);
                    if (profile != null)
                    {
                        BuildService.Run(profile, true);
                    }
                }
                finally
                {
                    _building = false;
                    if (this != null && _profileDropdown != null)
                    {
                        RefreshAll();
                    }
                }
            };
        }

        private void RevealLastBuild()
        {
            var path = FindLastSuccessfulOutput();
            if (path != null)
            {
                EditorUtility.RevealInFinder(path);
            }
        }

        // ---- Refreshing ----

        private void RefreshAll()
        {
            if (_profileDropdown == null)
            {
                return;
            }

            var profiles = Settings.Profiles;
            _selectedIndex = Mathf.Clamp(_selectedIndex, 0, Mathf.Max(0, profiles.Count - 1));

            _profileDropdown.choices = ProfileNames();
            if (profiles.Count > 0)
            {
                _profileDropdown.SetValueWithoutNotify(profiles[_selectedIndex].Name);
            }
            else
            {
                _profileDropdown.SetValueWithoutNotify(string.Empty);
            }

            RefreshProfile();
            RefreshVersion();
            RefreshHistory();
        }

        private void RefreshProfile()
        {
            BuildProfileFields();
            UpdateProfileState();
            UpdateButtons();
        }

        private void BuildProfileFields()
        {
            _profileFields.Clear();
            _scenesField = null;
            _serialized = null;

            if (SelectedProfile == null)
            {
                _profileFields.Add(new Label("There are no profiles yet. Press New to create one."));
                return;
            }

            _serialized = new SerializedObject(Settings);
            var element = _serialized.FindProperty("_profiles").GetArrayElementAtIndex(_selectedIndex);

            AddField(element, "_name", "Name");
            AddField(element, "_platform", "Platform");
            AddField(element, "_useBuildSettingsScenes", "Use Build Settings scenes");
            _scenesField = AddField(element, "_scenes", "Scenes");
            AddField(element, "_scriptingDefines", "Scripting defines");
            AddField(element, "_developmentBuild", "Development build");
            AddField(element, "_scriptDebugging", "Script debugging");
            AddField(element, "_autoIncrementBuildNumber", "Auto-increment build number");
            AddField(element, "_runPreflightChecks", "Run pre-build checks");

            _profileFields.Bind(_serialized);
            _profileFields.TrackSerializedObjectValue(_serialized, _ => OnProfileEdited());
        }

        private VisualElement AddField(SerializedProperty element, string name, string label)
        {
            var field = new PropertyField(element.FindPropertyRelative(name), label);
            _profileFields.Add(field);
            return field;
        }

        private void OnProfileEdited()
        {
            Settings.SaveSettings();

            var profiles = Settings.Profiles;
            _profileDropdown.choices = ProfileNames();
            if (_selectedIndex < profiles.Count)
            {
                _profileDropdown.SetValueWithoutNotify(profiles[_selectedIndex].Name);
            }

            UpdateProfileState();
        }

        /// <summary>Shows or hides what depends on the selected profile's values.</summary>
        private void UpdateProfileState()
        {
            var profile = SelectedProfile;

            if (_scenesField != null && profile != null)
            {
                _scenesField.style.display = profile.UseBuildSettingsScenes ? DisplayStyle.None : DisplayStyle.Flex;
            }

            var note = string.Empty;
            if (profile != null)
            {
                var target = StudioBuildPlatforms.ToBuildTarget(profile.Platform);
                if (target != EditorUserBuildSettings.activeBuildTarget)
                {
                    note = $"The active platform is {EditorUserBuildSettings.activeBuildTarget}. Building {StudioBuildPlatforms.DisplayName(profile.Platform)} "
                           + "makes Unity switch platform, which can take a while the first time. The platform module must be installed.";
                }
            }

            _platformNote.text = note;
            _platformNote.style.display = note.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void RefreshVersion()
        {
            var valid = BuildVersion.TryParse(PlayerSettings.bundleVersion, out var version);
            _versionLabel.text = valid
                ? $"Version {version}    Next build number {Settings.NextBuildNumber}"
                : $"Version '{PlayerSettings.bundleVersion}' is not a number like 1.2.3. Fix it in Project Settings > Player.";
            _bumpPatchButton.SetEnabled(valid);
            _bumpMinorButton.SetEnabled(valid);
            _bumpMajorButton.SetEnabled(valid);
        }

        private void UpdateButtons()
        {
            var hasProfile = SelectedProfile != null;
            _buildButton.text = _building ? "Building..." : "Build";
            _buildButton.SetEnabled(hasProfile && !_building);
            _duplicateButton.SetEnabled(hasProfile && !_building);
            _deleteButton.SetEnabled(hasProfile && !_building);
            _openFolderButton.SetEnabled(FindLastSuccessfulOutput() != null);
        }

        private void RefreshHistory()
        {
            _resultArea.Clear();
            _resultArea.ClearClassList();
            _resultArea.AddToClassList("build-manager-result");
            _historyList.Clear();

            var entries = BuildHistoryStore.Load().entries;
            if (entries.Count == 0)
            {
                _resultArea.style.display = DisplayStyle.None;
                _historyList.Add(new Label("No builds yet."));
                UpdateButtons();
                return;
            }

            _resultArea.style.display = DisplayStyle.Flex;
            ShowLatest(entries[0]);

            foreach (var entry in entries)
            {
                var row = new Label(DescribeEntry(entry));
                row.AddToClassList("build-manager-history-row");
                row.AddToClassList("build-manager-history-row--" + (entry.status ?? string.Empty).ToLowerInvariant());
                _historyList.Add(row);
            }

            UpdateButtons();
        }

        private void ShowLatest(BuildReportData report)
        {
            _resultArea.AddToClassList("build-manager-result--" + (report.status ?? string.Empty).ToLowerInvariant());

            var title = new Label($"{report.status}: {report.profileName}");
            title.AddToClassList("build-manager-result__title");
            _resultArea.Add(title);

            AddResultLine(report.message);

            if (report.Succeeded)
            {
                AddResultLine($"{BuildReportFormat.Size(report.sizeBytes)} in {BuildReportFormat.Duration(report.durationSeconds)}, "
                              + $"{report.warningCount} warning(s), {report.errorCount} error(s).");
                AddResultLine("Output: " + report.outputPath);
            }

            foreach (var check in report.preflight)
            {
                AddResultLine($"{check.title}: {check.summary}");
            }
        }

        private void AddResultLine(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            var label = new Label(text);
            label.AddToClassList("build-manager-result__text");
            _resultArea.Add(label);
        }

        // ---- Helpers ----

        private static string DescribeEntry(BuildReportData entry)
        {
            var build = string.IsNullOrEmpty(entry.version) ? string.Empty : $" | {entry.version} (b{entry.buildNumber})";
            var size = entry.Succeeded ? $" | {BuildReportFormat.Size(entry.sizeBytes)} | {BuildReportFormat.Duration(entry.durationSeconds)}" : string.Empty;
            return $"{entry.status} | {entry.profileName}{build}{size} | {entry.finishedUtc}";
        }

        private static string FindLastSuccessfulOutput()
        {
            foreach (var entry in BuildHistoryStore.Load().entries)
            {
                if (entry.Succeeded && !string.IsNullOrEmpty(entry.outputPath) && Directory.Exists(entry.outputPath))
                {
                    return entry.outputPath;
                }
            }

            return null;
        }

        private static List<string> ProfileNames()
        {
            var names = new List<string>();
            foreach (var profile in Settings.Profiles)
            {
                names.Add(profile.Name);
            }

            return names;
        }
    }
}
