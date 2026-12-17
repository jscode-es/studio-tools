using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.SceneAuditor
{
    /// <summary>
    /// Audits the open scene(s) in small slices (so the editor never freezes), shows each metric against the budget of a
    /// platform and lists the most expensive objects. It only reads the scene.
    /// </summary>
    public sealed class SceneAuditorWindow : EditorWindow
    {
        private const string UxmlPath = "Packages/com.studio.optimization/Editor/SceneAuditor.uxml";
        private const double SliceMilliseconds = 8d;
        private const float RowHeight = 40f;

        private static readonly string[] s_sortLabels = { "Triangles", "Draw calls", "Memory" };

        private Button _analyzeButton;
        private Button _cancelButton;
        private DropdownField _platformDropdown;
        private DropdownField _sortDropdown;
        private VisualElement _progressArea;
        private VisualElement _emptyArea;
        private VisualElement _resultsArea;
        private VisualElement _metricsArea;
        private VisualElement _findingsArea;
        private Foldout _findingsFoldout;
        private Label _summaryLabel;
        private ProgressBar _progressBar;
        private ListView _topList;

        private SceneSnapshotCollector _collector;
        private SceneSnapshot _snapshot;
        private SceneAuditReport _report;
        private string _platformName;
        private SceneObjectSort _sort = SceneObjectSort.Triangles;
        private string _startError;

        [MenuItem(StudioMenuPaths.Optimization + "Scene Auditor", false, StudioMenuPriority.Optimization)]
        public static void Open()
        {
            var window = GetWindow<SceneAuditorWindow>();
            window.titleContent = new GUIContent("Scene Auditor");
            window.minSize = new Vector2(520f, 420f);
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

            _analyzeButton = root.Q<Button>("analyze-button");
            _cancelButton = root.Q<Button>("cancel-button");
            _platformDropdown = root.Q<DropdownField>("platform-dropdown");
            _sortDropdown = root.Q<DropdownField>("sort-dropdown");
            _progressArea = root.Q<VisualElement>("progress-area");
            _emptyArea = root.Q<VisualElement>("empty-area");
            _resultsArea = root.Q<VisualElement>("results-area");
            _metricsArea = root.Q<VisualElement>("metrics-area");
            _findingsArea = root.Q<VisualElement>("findings-area");
            _findingsFoldout = root.Q<Foldout>("findings-foldout");
            _summaryLabel = root.Q<Label>("summary-label");
            _progressBar = root.Q<ProgressBar>("progress-bar");
            _topList = root.Q<ListView>("top-list");
            var settingsButton = root.Q<Button>("settings-button");

            if (_analyzeButton == null || _cancelButton == null || _platformDropdown == null || _sortDropdown == null
                || _progressArea == null || _emptyArea == null || _resultsArea == null || _metricsArea == null
                || _findingsArea == null || _findingsFoldout == null || _summaryLabel == null || _progressBar == null
                || _topList == null || settingsButton == null)
            {
                // Happens when the UXML and the code are out of sync, for example while scripts are recompiling.
                _analyzeButton = null;
                root.Clear();
                root.Add(new HelpBox("The window layout does not match its code. Close and reopen the window.", HelpBoxMessageType.Error));
                return;
            }

            _topList.makeItem = MakeRow;
            _topList.bindItem = BindRow;
            _topList.fixedItemHeight = RowHeight;
            _topList.selectionType = SelectionType.None;
            _topList.itemsSource = new List<SceneObjectRow>();

            _sortDropdown.choices = new List<string>(s_sortLabels);
            _sortDropdown.SetValueWithoutNotify(s_sortLabels[(int)_sort]);
            _sortDropdown.RegisterValueChangedCallback(evt =>
            {
                var index = _sortDropdown.index;
                _sort = index >= 0 && index < s_sortLabels.Length ? (SceneObjectSort)index : SceneObjectSort.Triangles;
                Reanalyze();
                RefreshView();
            });

            _platformDropdown.RegisterValueChangedCallback(evt =>
            {
                _platformName = evt.newValue;
                Reanalyze();
                RefreshView();
            });

            _analyzeButton.clicked += BeginRun;
            _cancelButton.clicked += Cancel;
            settingsButton.clicked += () => SettingsService.OpenProjectSettings(StudioPaths.SettingsPagePath);

            RefreshPlatforms();
            Reanalyze();
            RefreshView();
        }

        private void OnDisable()
        {
            EditorApplication.update -= Tick;
        }

        private void OnFocus()
        {
            // The budgets may have been edited in Project Settings: re-evaluate the last snapshot with the current values.
            if (_analyzeButton != null && _collector == null)
            {
                RefreshPlatforms();
                Reanalyze();
                RefreshView();
            }
        }

        // ---- Running an audit ----

        private void BeginRun()
        {
            if (_collector != null)
            {
                return;
            }

            _startError = null;

            try
            {
                var scenes = SceneSnapshotCollector.GetOpenScenes();
                if (scenes.Count == 0)
                {
                    _startError = "No scene is open. Open a scene and analyze again.";
                }
                else
                {
                    _collector = new SceneSnapshotCollector(scenes);
                    _snapshot = null;
                    _report = null;
                    EditorApplication.update -= Tick;
                    EditorApplication.update += Tick;
                }
            }
            catch (System.Exception exception)
            {
                _collector = null;
                _startError = "The audit could not start: " + exception.Message;
            }

            RefreshView();
        }

        private void Tick()
        {
            if (_collector == null)
            {
                EditorApplication.update -= Tick;
                return;
            }

            try
            {
                _collector.Step(SliceMilliseconds);
            }
            catch (System.Exception exception)
            {
                // A scene object destroyed in the middle of the audit, for example.
                EditorApplication.update -= Tick;
                _collector = null;
                _startError = "The audit stopped: " + exception.Message;
                RefreshView();
                return;
            }

            UpdateProgress();

            if (!_collector.IsDone)
            {
                return;
            }

            EditorApplication.update -= Tick;
            _snapshot = _collector.Snapshot;
            _collector = null;
            Reanalyze();
            RefreshView();
        }

        private void Cancel()
        {
            EditorApplication.update -= Tick;
            _collector = null;
            RefreshView();
        }

        private void Reanalyze()
        {
            if (_snapshot == null)
            {
                _report = null;
                return;
            }

            var settings = SceneAuditorSettings.instance;
            var budget = settings.FindPlatform(_platformName);
            _report = SceneAuditAnalyzer.Analyze(_snapshot, settings.ToRules(budget, _sort));
        }

        private void RefreshPlatforms()
        {
            var settings = SceneAuditorSettings.instance;
            var names = new List<string>();
            foreach (var platform in settings.Platforms)
            {
                if (platform != null && !string.IsNullOrEmpty(platform.Name))
                {
                    names.Add(platform.Name);
                }
            }

            if (names.Count == 0)
            {
                names.Add(settings.FindPlatform(null).Name);
            }

            if (string.IsNullOrEmpty(_platformName) || !names.Contains(_platformName))
            {
                _platformName = names.Contains(settings.DefaultPlatform) ? settings.DefaultPlatform : names[0];
            }

            _platformDropdown.choices = names;
            _platformDropdown.SetValueWithoutNotify(_platformName);
        }

        // ---- View ----

        private void RefreshView()
        {
            var running = _collector != null;
            var hasReport = _report != null && !running;

            SetVisible(_progressArea, running);
            SetVisible(_resultsArea, hasReport);
            SetVisible(_emptyArea, !running && !hasReport);

            if (running)
            {
                UpdateProgress();
            }
            else if (hasReport)
            {
                BuildResults();
            }
            else
            {
                BuildEmptyArea();
            }

            _analyzeButton.SetEnabled(!running);
        }

        private void UpdateProgress()
        {
            if (_collector == null)
            {
                return;
            }

            _progressBar.value = _collector.Progress * 100f;
            _progressBar.title = $"Reading the scene... {_collector.Processed} / {_collector.Total}";
        }

        private void BuildEmptyArea()
        {
            _emptyArea.Clear();

            if (_startError != null)
            {
                _emptyArea.Add(new HelpBox(_startError, HelpBoxMessageType.Error));
                return;
            }

            _emptyArea.Add(new StudioEmptyState(
                "Nothing analyzed yet",
                "Open a scene and press Analyze. You will see its triangles, draw calls, materials, memory and lights next to the budget of the chosen platform."));
        }

        private void BuildResults()
        {
            _summaryLabel.text = $"{_report.SceneName} on {_report.PlatformName}: {DescribeStatus(_report.OverallStatus)} ({_report.ObjectCount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} renderers)";
            _summaryLabel.RemoveFromClassList("scene-auditor-text--ok");
            _summaryLabel.RemoveFromClassList("scene-auditor-text--warning");
            _summaryLabel.RemoveFromClassList("scene-auditor-text--over");
            var textClass = TextClassFor(_report.OverallStatus);
            if (textClass != null)
            {
                _summaryLabel.AddToClassList(textClass);
            }

            _metricsArea.Clear();
            foreach (var metric in _report.Metrics)
            {
                _metricsArea.Add(MakeMetricRow(metric));
            }

            BuildFindings();

            _topList.itemsSource = _report.TopObjects;
            _topList.Rebuild();
        }

        private void BuildFindings()
        {
            _findingsArea.Clear();
            _findingsFoldout.text = $"Suggestions ({_report.Findings.Count})";

            if (_report.Findings.Count == 0)
            {
                _findingsArea.Add(new Label("Nothing to suggest: no objects without LODs, no avoidable mesh colliders and no unbatched duplicates."));
                return;
            }

            foreach (var finding in _report.Findings)
            {
                _findingsArea.Add(MakeFindingRow(finding));
            }
        }

        private static VisualElement MakeMetricRow(SceneMetric metric)
        {
            var row = new VisualElement();
            row.AddToClassList("scene-auditor-metric");

            var label = new Label(metric.Label);
            label.AddToClassList("scene-auditor-metric__label");
            row.Add(label);

            var track = new VisualElement();
            track.AddToClassList("scene-auditor-metric__track");
            var fill = new VisualElement();
            fill.AddToClassList("scene-auditor-metric__fill");
            fill.AddToClassList(StatusClassFor(metric.Status));
            var fraction = metric.Limit > 0 ? Mathf.Clamp01((float)metric.Ratio) : 0f;
            fill.style.width = new Length(fraction * 100f, LengthUnit.Percent);
            track.Add(fill);
            row.Add(track);

            var text = SceneAuditFormat.Metric(metric);
            if (metric.Limit > 0)
            {
                text += $"  ({SceneAuditFormat.Percent(metric.Ratio)})";
            }

            var value = new Label(text);
            value.AddToClassList("scene-auditor-metric__value");
            var valueClass = TextClassFor(metric.Status);
            if (valueClass != null)
            {
                value.AddToClassList(valueClass);
            }

            value.tooltip = metric.Limit > 0 ? "Measured value / budget of the platform" : "This platform has no limit for this metric";
            row.Add(value);
            return row;
        }

        private static VisualElement MakeFindingRow(SceneFinding finding)
        {
            var row = new VisualElement();
            row.AddToClassList("scene-auditor-finding");

            var severity = new Label(finding.Severity == SceneFindingSeverity.Warning ? "Warning" : "Info");
            severity.AddToClassList("scene-auditor-finding__severity");
            severity.AddToClassList(finding.Severity == SceneFindingSeverity.Warning ? "scene-auditor-text--warning" : "scene-auditor-text--ok");
            row.Add(severity);

            var message = new Label(finding.Message);
            message.AddToClassList("scene-auditor-finding__message");
            row.Add(message);

            var select = new Button(() => SelectObjects(finding.Targets)) { text = $"Select ({finding.Count})" };
            select.tooltip = "Select these objects in the scene";
            row.Add(select);
            return row;
        }

        private static string DescribeStatus(BudgetStatus status)
        {
            switch (status)
            {
                case BudgetStatus.Over:
                    return "over budget";
                case BudgetStatus.Warning:
                    return "close to the limit";
                case BudgetStatus.Ok:
                    return "within budget";
                default:
                    return "no limits set for this platform";
            }
        }

        private static string StatusClassFor(BudgetStatus status)
        {
            switch (status)
            {
                case BudgetStatus.Over:
                    return "scene-auditor-status--over";
                case BudgetStatus.Warning:
                    return "scene-auditor-status--warning";
                case BudgetStatus.Ok:
                    return "scene-auditor-status--ok";
                default:
                    return "scene-auditor-status--notset";
            }
        }

        private static string TextClassFor(BudgetStatus status)
        {
            switch (status)
            {
                case BudgetStatus.Over:
                    return "scene-auditor-text--over";
                case BudgetStatus.Warning:
                    return "scene-auditor-text--warning";
                case BudgetStatus.Ok:
                    return "scene-auditor-text--ok";
                default:
                    return null;
            }
        }

        private static void SetVisible(VisualElement element, bool visible)
        {
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // ---- Rows of the most expensive objects ----

        private VisualElement MakeRow()
        {
            var row = new VisualElement();
            row.AddToClassList("scene-auditor-row");

            var text = new VisualElement();
            text.AddToClassList("scene-auditor-row__text");
            var name = new Label { name = "name" };
            name.AddToClassList("scene-auditor-row__name");
            var path = new Label { name = "path" };
            path.AddToClassList("scene-auditor-row__path");
            text.Add(name);
            text.Add(path);
            row.Add(text);

            foreach (var figure in new[] { "triangles", "draws", "memory" })
            {
                var label = new Label { name = figure };
                label.AddToClassList("scene-auditor-row__figure");
                row.Add(label);
            }

            row.RegisterCallback<ClickEvent>(_ =>
            {
                var data = row.userData as SceneObjectRow;
                if (data != null)
                {
                    SelectObjects(new List<Object> { data.Target });
                }
            });

            return row;
        }

        private void BindRow(VisualElement row, int index)
        {
            if (_report == null || index < 0 || index >= _report.TopObjects.Count)
            {
                return;
            }

            var data = _report.TopObjects[index];
            row.userData = data;

            row.Q<Label>("name").text = data.Name;
            var path = row.Q<Label>("path");
            path.text = data.Path;
            path.tooltip = data.Path;

            var triangles = row.Q<Label>("triangles");
            triangles.text = data.Triangles.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " tri";
            var draws = row.Q<Label>("draws");
            draws.text = data.DrawCalls.ToString(System.Globalization.CultureInfo.InvariantCulture) + " mat";
            row.Q<Label>("memory").text = SceneAuditFormat.Value(data.MemoryBytes, SceneMetricUnit.Bytes);

            triangles.tooltip = "Triangles of its mesh";
            draws.tooltip = "Material slots (one draw call each)";
            row.Q<Label>("memory").tooltip = "Its mesh plus its distinct textures, even when shared with other objects";
        }

        private static void SelectObjects(List<Object> targets)
        {
            var existing = new List<Object>();
            foreach (var target in targets)
            {
                // A target can be gone if the scene changed after the audit.
                if (target != null)
                {
                    existing.Add(target);
                }
            }

            if (existing.Count == 0)
            {
                return;
            }

            Selection.objects = existing.ToArray();
            EditorGUIUtility.PingObject(existing[0]);
        }
    }
}
