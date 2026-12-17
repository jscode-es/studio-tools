using System.Collections.Generic;
using System.IO;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>
    /// Validates the project's assets in small slices (so the editor never freezes) and lists the problems by severity.
    /// </summary>
    public sealed class AssetValidatorWindow : EditorWindow
    {
        private const string UxmlPath = "Packages/com.studio.assets/Editor/AssetValidator.uxml";
        private const double SliceMilliseconds = 8d;
        private const float RowHeight = 46f;

        private static readonly string[] s_severityClasses =
        {
            "asset-validator-row__severity--error",
            "asset-validator-row__severity--warning",
            "asset-validator-row__severity--info",
        };

        private Button _validateProjectButton;
        private Button _validateFolderButton;
        private Button _fixAllButton;
        private Button _cancelButton;
        private VisualElement _progressArea;
        private VisualElement _emptyArea;
        private VisualElement _resultsArea;
        private VisualElement _noticeArea;
        private ProgressBar _progressBar;
        private ListView _listView;
        private Toggle _errorsToggle;
        private Toggle _warningsToggle;
        private Toggle _infoToggle;
        private string _query = string.Empty;

        private AssetValidationRun _run;
        private string _lastScope;
        private int _lastChecked;
        private bool _hasResults;
        private string _startError;
        private string _notice;
        private bool _noticeIsError;
        private List<AssetIssue> _all = new List<AssetIssue>();
        private readonly List<AssetIssue> _visible = new List<AssetIssue>();

        [MenuItem(StudioMenuPaths.Assets + "Asset Validator", false, StudioMenuPriority.Assets)]
        public static void Open()
        {
            var window = GetWindow<AssetValidatorWindow>();
            window.titleContent = new GUIContent("Asset Validator");
            window.minSize = new Vector2(480f, 360f);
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

            _validateProjectButton = root.Q<Button>("validate-project-button");
            _validateFolderButton = root.Q<Button>("validate-folder-button");
            _fixAllButton = root.Q<Button>("fix-all-button");
            _cancelButton = root.Q<Button>("cancel-button");
            _progressArea = root.Q<VisualElement>("progress-area");
            _emptyArea = root.Q<VisualElement>("empty-area");
            _resultsArea = root.Q<VisualElement>("results-area");
            _noticeArea = root.Q<VisualElement>("notice-area");
            _progressBar = root.Q<ProgressBar>("progress-bar");
            _listView = root.Q<ListView>("issue-list");
            _errorsToggle = root.Q<Toggle>("errors-toggle");
            _warningsToggle = root.Q<Toggle>("warnings-toggle");
            _infoToggle = root.Q<Toggle>("info-toggle");
            var settingsButton = root.Q<Button>("settings-button");
            var searchField = root.Q<ToolbarSearchField>("search-field");

            if (_validateProjectButton == null || _validateFolderButton == null || _fixAllButton == null
                || _cancelButton == null || _progressArea == null || _emptyArea == null || _resultsArea == null
                || _noticeArea == null || _progressBar == null || _listView == null || _errorsToggle == null
                || _warningsToggle == null || _infoToggle == null || settingsButton == null || searchField == null)
            {
                // Happens when the UXML and the code are out of sync, for example while scripts are recompiling.
                _listView = null;
                root.Clear();
                root.Add(new HelpBox("The window layout does not match its code. Close and reopen the window.", HelpBoxMessageType.Error));
                return;
            }

            _listView.makeItem = MakeRow;
            _listView.bindItem = BindRow;
            _listView.fixedItemHeight = RowHeight;
            _listView.selectionType = SelectionType.None;
            _listView.itemsSource = _visible;

            _validateProjectButton.clicked += () =>
            {
                _notice = null;
                Start(null);
            };
            _validateFolderButton.clicked += () =>
            {
                var folder = GetSelectedFolder();
                if (folder != null)
                {
                    _notice = null;
                    Start(folder);
                }
            };
            _cancelButton.clicked += Cancel;
            _fixAllButton.clicked += FixAll;
            settingsButton.clicked += () => SettingsService.OpenProjectSettings(StudioPaths.SettingsPagePath);

            _errorsToggle.RegisterValueChangedCallback(_ => RefreshList());
            _warningsToggle.RegisterValueChangedCallback(_ => RefreshList());
            _infoToggle.RegisterValueChangedCallback(_ => RefreshList());
            searchField.RegisterValueChangedCallback(evt =>
            {
                _query = evt.newValue ?? string.Empty;
                RefreshList();
            });

            RefreshView();
        }

        private void OnDisable()
        {
            EditorApplication.update -= Tick;
        }

        private void OnSelectionChange()
        {
            if (_listView != null)
            {
                RefreshButtons();
            }
        }

        // ---- Running a validation ----

        private void Start(string scopeFolder)
        {
            if (_run != null)
            {
                return;
            }

            _startError = null;

            try
            {
                var projectRoot = Directory.GetParent(Application.dataPath).FullName;
                var folder = scopeFolder ?? "Assets";
                var paths = EnumerateAssets(projectRoot, folder);
                var rootEntries = scopeFolder == null ? GetVisibleEntryNames(Path.Combine(projectRoot, "Assets")) : null;

                _run = new AssetValidationRun(paths, rootEntries, AssetValidatorSettings.instance.ToRules(), new UnityAssetSource());
                _lastScope = scopeFolder;
                _hasResults = false;
                _all = new List<AssetIssue>();
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
            catch (System.Exception exception)
            {
                _run = null;
                _startError = "The validation could not start: " + exception.Message;
            }

            RefreshView();
        }

        private void Tick()
        {
            if (_run == null)
            {
                EditorApplication.update -= Tick;
                return;
            }

            _run.Step(SliceMilliseconds);
            UpdateProgress();

            if (!_run.IsDone)
            {
                return;
            }

            EditorApplication.update -= Tick;
            _all = _run.GetSortedIssues();
            _lastChecked = _run.Total;
            _run = null;
            _hasResults = true;
            RefreshView();
        }

        private void Cancel()
        {
            EditorApplication.update -= Tick;
            _run = null;
            _hasResults = false;
            RefreshView();
        }

        private static List<string> EnumerateAssets(string projectRoot, string folderAssetPath)
        {
            var result = new List<string>();
            var pending = new Stack<string>();
            pending.Push(folderAssetPath);

            while (pending.Count > 0)
            {
                var current = pending.Pop();
                var absolute = Path.Combine(projectRoot, current);

                foreach (var directory in Directory.GetDirectories(absolute))
                {
                    var name = Path.GetFileName(directory);
                    if (IsHiddenByUnity(name))
                    {
                        continue;
                    }

                    pending.Push(current + "/" + name);
                }

                foreach (var file in Directory.GetFiles(absolute))
                {
                    var name = Path.GetFileName(file);
                    if (IsHiddenByUnity(name) || name.EndsWith(".meta", System.StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    result.Add(current + "/" + name);
                }
            }

            result.Sort(System.StringComparer.OrdinalIgnoreCase);
            return result;
        }

        private static List<string> GetVisibleEntryNames(string absoluteFolder)
        {
            var names = new List<string>();
            foreach (var entry in Directory.GetFileSystemEntries(absoluteFolder))
            {
                var name = Path.GetFileName(entry);
                if (!IsHiddenByUnity(name) && !name.EndsWith(".meta", System.StringComparison.OrdinalIgnoreCase))
                {
                    names.Add(name);
                }
            }

            return names;
        }

        // Unity ignores hidden entries and names ending with '~'.
        private static bool IsHiddenByUnity(string name)
        {
            return name.StartsWith(".", System.StringComparison.Ordinal) || name.EndsWith("~", System.StringComparison.Ordinal);
        }

        private static string GetSelectedFolder()
        {
            var selected = Selection.activeObject;
            if (selected == null)
            {
                return null;
            }

            var path = AssetDatabase.GetAssetPath(selected);
            var isUnderAssets = path == "Assets" || path.StartsWith("Assets/", System.StringComparison.Ordinal);
            return isUnderAssets && AssetDatabase.IsValidFolder(path) ? path : null;
        }

        // ---- View ----

        private void RefreshView()
        {
            var running = _run != null;
            var hasIssues = _hasResults && _all.Count > 0;

            SetVisible(_progressArea, running);
            SetVisible(_resultsArea, hasIssues && !running);
            SetVisible(_emptyArea, !running && !hasIssues);

            if (running)
            {
                UpdateProgress();
            }
            else if (hasIssues)
            {
                RefreshNotice();
                RefreshList();
            }
            else
            {
                BuildEmptyArea();
            }

            RefreshButtons();
        }

        private void RefreshButtons()
        {
            var running = _run != null;
            _validateProjectButton.SetEnabled(!running);
            _validateFolderButton.SetEnabled(!running && GetSelectedFolder() != null);
        }

        private void UpdateProgress()
        {
            if (_run == null)
            {
                return;
            }

            _progressBar.value = _run.Progress * 100f;
            _progressBar.title = $"Checking assets... {_run.Processed} / {_run.Total}";
        }

        private void BuildEmptyArea()
        {
            _emptyArea.Clear();

            if (_startError != null)
            {
                _emptyArea.Add(new HelpBox(_startError, HelpBoxMessageType.Error));
                return;
            }

            if (_notice != null)
            {
                _emptyArea.Add(new HelpBox(_notice, _noticeIsError ? HelpBoxMessageType.Error : HelpBoxMessageType.Info));
            }

            _emptyArea.Add(_hasResults
                ? new StudioEmptyState("No issues found", $"{_lastChecked} assets were checked and all of them follow the rules.")
                : new StudioEmptyState(
                    "Nothing validated yet",
                    "Validate the whole project, or select a folder in the Project window and validate only that."));
        }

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

        private void RefreshList()
        {
            var errors = 0;
            var warnings = 0;
            var infos = 0;
            foreach (var issue in _all)
            {
                switch (issue.Severity)
                {
                    case IssueSeverity.Error:
                        errors++;
                        break;
                    case IssueSeverity.Warning:
                        warnings++;
                        break;
                    default:
                        infos++;
                        break;
                }
            }

            _errorsToggle.text = $"Errors ({errors})";
            _warningsToggle.text = $"Warnings ({warnings})";
            _infoToggle.text = $"Info ({infos})";

            _visible.Clear();
            var fixable = 0;
            foreach (var issue in _all)
            {
                if (!IsSeverityShown(issue.Severity) || !MatchesQuery(issue))
                {
                    continue;
                }

                _visible.Add(issue);
                if (issue.IsFixable)
                {
                    fixable++;
                }
            }

            _fixAllButton.text = $"Fix all ({fixable})";
            _fixAllButton.SetEnabled(fixable > 0);
            _listView.Rebuild();
        }

        private bool IsSeverityShown(IssueSeverity severity)
        {
            switch (severity)
            {
                case IssueSeverity.Error:
                    return _errorsToggle.value;
                case IssueSeverity.Warning:
                    return _warningsToggle.value;
                default:
                    return _infoToggle.value;
            }
        }

        private bool MatchesQuery(AssetIssue issue)
        {
            if (string.IsNullOrWhiteSpace(_query))
            {
                return true;
            }

            return issue.AssetPath.IndexOf(_query, System.StringComparison.OrdinalIgnoreCase) >= 0
                   || issue.Message.IndexOf(_query, System.StringComparison.OrdinalIgnoreCase) >= 0
                   || issue.RuleId.IndexOf(_query, System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void SetVisible(VisualElement element, bool visible)
        {
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // ---- Rows ----

        private VisualElement MakeRow()
        {
            var row = new VisualElement();
            row.AddToClassList("asset-validator-row");

            var severity = new Label { name = "severity" };
            severity.AddToClassList("asset-validator-row__severity");
            row.Add(severity);

            var text = new VisualElement();
            text.AddToClassList("asset-validator-row__text");
            var path = new Label { name = "path" };
            path.AddToClassList("asset-validator-row__path");
            var message = new Label { name = "message" };
            message.AddToClassList("asset-validator-row__message");
            text.Add(path);
            text.Add(message);
            row.Add(text);

            row.Add(new Button { name = "fix", text = "Fix" });

            row.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.target is Button)
                {
                    return;
                }

                var issue = row.userData as AssetIssue;
                if (issue != null)
                {
                    PingAsset(issue.AssetPath);
                }
            });

            return row;
        }

        private void BindRow(VisualElement row, int index)
        {
            var issue = _visible[index];
            row.userData = issue;

            var severity = row.Q<Label>("severity");
            severity.text = issue.Severity.ToString();
            foreach (var cssClass in s_severityClasses)
            {
                severity.RemoveFromClassList(cssClass);
            }

            severity.AddToClassList(s_severityClasses[(int)issue.Severity]);

            var path = row.Q<Label>("path");
            path.text = issue.AssetPath;
            path.tooltip = issue.AssetPath;

            var message = row.Q<Label>("message");
            message.text = issue.Message;
            message.tooltip = issue.Message;

            var fix = row.Q<Button>("fix");
            SetVisible(fix, issue.IsFixable);
            fix.tooltip = issue.IsFixable ? issue.Fix.Description : string.Empty;
            fix.clickable = new Clickable(() => FixOne(issue));
        }

        private static void PingAsset(string assetPath)
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(assetPath);
            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
        }

        // ---- Fixes ----

        private void FixOne(AssetIssue issue)
        {
            // Pressing Fix on a row is the confirmation for that one change; its exact effect is the button tooltip.
            ApplyFixes(new[] { issue });
        }

        private void FixAll()
        {
            var fixable = new List<AssetIssue>();
            var renames = 0;
            var importChanges = 0;
            foreach (var issue in _visible)
            {
                if (!issue.IsFixable)
                {
                    continue;
                }

                fixable.Add(issue);
                if (issue.Fix.Kind == AssetFixKind.Rename)
                {
                    renames++;
                }
                else
                {
                    importChanges++;
                }
            }

            if (fixable.Count == 0)
            {
                return;
            }

            var confirmed = EditorUtility.DisplayDialog(
                "Fix all",
                $"Apply the automatic fixes of the {fixable.Count} issue(s) shown?\n\n" +
                $"- Renames: up to {renames} (references keep working, because the asset GUID does not change)\n" +
                $"- Import-setting changes: up to {importChanges} (the textures are reimported)\n\n" +
                "These changes cannot be undone with Undo.",
                "Fix all",
                "Cancel");

            if (confirmed)
            {
                ApplyFixes(fixable);
            }
        }

        private void ApplyFixes(IEnumerable<AssetIssue> issues)
        {
            var result = AssetFixer.Apply(issues, new UnityAssetFixOperations());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            _noticeIsError = result.Errors.Count > 0;
            _notice = $"{result.Applied} fix(es) applied.";
            if (_noticeIsError)
            {
                _notice += "\n" + string.Join("\n", result.Errors);
            }

            StudioLog.Info("Asset Validator. " + _notice);

            // Validate the same scope again so the list reflects the new state of the project.
            Start(_lastScope);
        }
    }
}
