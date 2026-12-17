using System;
using System.Collections.Generic;
using System.Diagnostics;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.ProjectExplorer
{
    /// <summary>
    /// Answers three questions about the assets of a project: where is this one used, which ones does nothing use, and which
    /// files are the same. The project is scanned a few assets per editor tick, so the editor stays usable.
    /// </summary>
    public sealed class ProjectExplorerWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.assets/Editor/Explorer/ProjectExplorer.uss";
        private const int PageSize = 100;
        private const int BudgetMilliseconds = 15;

        private enum Tab
        {
            UsedBy,
            Unused,
            Duplicates,
        }

        private enum Phase
        {
            Idle,
            References,
            Duplicates,
        }

        private sealed class Result
        {
            public AssetGraph Graph;
            public List<string> Unused = new List<string>();
            public Dictionary<string, long> Sizes = new Dictionary<string, long>();
            public IReadOnlyList<DuplicateGroup> Groups = Array.Empty<DuplicateGroup>();
            public int AssetCount;
            public double Seconds;
            public DateTime Finished;
            public bool EverySceneIsUsed;
            public int BuildSceneCount;
        }

        private static Result s_result;

        private Tab _tab = Tab.UsedBy;
        private Phase _phase = Phase.Idle;
        private GraphScan _graphScan;
        private DuplicateScan _duplicateScan;
        private List<string> _scannedAssets;
        private Stopwatch _timer;
        private string _filter = string.Empty;
        private int _shown = PageSize;

        private VisualElement _page;
        private VisualElement _body;
        private ProgressBar _progress;
        private Label _status;
        private Button _scanButton;
        private Button _cancelButton;

        [MenuItem(StudioMenuPaths.Assets + "Project Explorer", false, StudioMenuPriority.Assets + 1)]
        public static void Open()
        {
            var window = GetWindow<ProjectExplorerWindow>();
            window.titleContent = new GUIContent("Project Explorer");
            window.minSize = new Vector2(400f, 340f);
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

            _page = new ScrollView();
            _page.AddToClassList("studio-root");
            root.Add(_page);

            _page.Add(MakeLabel("Project Explorer", "studio-title"));
            _page.Add(MakeLabel("Where an asset is used, which assets nothing uses, and which files are the same. Scan the project first.", "studio-subtitle"));

            var bar = new VisualElement();
            bar.AddToClassList("pe-bar");
            _scanButton = new Button(StartScan) { text = "Scan project" };
            _cancelButton = new Button(CancelScan) { text = "Cancel" };
            bar.Add(_scanButton);
            bar.Add(_cancelButton);
            _page.Add(bar);

            _progress = new ProgressBar();
            _page.Add(_progress);
            _status = MakeLabel(string.Empty, "pe-status");
            _page.Add(_status);

            var tabs = new VisualElement();
            tabs.name = "tabs";
            tabs.AddToClassList("pe-tabs");
            _page.Add(tabs);

            _body = new VisualElement();
            _page.Add(_body);

            RefreshAll();
        }

        private void OnEnable()
        {
            Selection.selectionChanged += OnSelectionChanged;
        }

        private void OnDisable()
        {
            Selection.selectionChanged -= OnSelectionChanged;
            EditorApplication.update -= Tick;
        }

        private void OnSelectionChanged()
        {
            if (_body != null && _tab == Tab.UsedBy && _phase == Phase.Idle)
            {
                RebuildBody();
            }
        }

        private void StartScan()
        {
            _scannedAssets = ExplorerProject.EnumerateAssets();
            _graphScan = new GraphScan(_scannedAssets, ExplorerProject.Dependencies);
            _duplicateScan = null;
            _timer = Stopwatch.StartNew();
            _phase = Phase.References;
            _shown = PageSize;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            RefreshAll();
        }

        private void CancelScan()
        {
            EditorApplication.update -= Tick;
            _phase = Phase.Idle;
            _graphScan = null;
            _duplicateScan = null;
            RefreshAll();
        }

        private void Tick()
        {
            if (_phase == Phase.References)
            {
                var done = _graphScan.Step(BudgetMilliseconds);
                _progress.value = _graphScan.Progress * 100f;
                _progress.title = $"Reading references {_graphScan.Done} / {_graphScan.Total}";
                if (done)
                {
                    BeginDuplicates();
                }
            }
            else if (_phase == Phase.Duplicates)
            {
                var done = _duplicateScan.Step(BudgetMilliseconds);
                _progress.value = _duplicateScan.Progress * 100f;
                _progress.title = $"Comparing files {_duplicateScan.Done} / {_duplicateScan.Total}";
                if (done)
                {
                    Finish();
                }
            }
            else
            {
                EditorApplication.update -= Tick;
            }
        }

        private void BeginDuplicates()
        {
            var settings = ProjectExplorerSettings.instance;
            var filters = settings.CreateFilters();

            var candidates = new List<DuplicateCandidate>();
            foreach (var path in _scannedAssets)
            {
                if (!filters.IsIgnored(path))
                {
                    candidates.Add(new DuplicateCandidate(path, ExplorerProject.SizeOf(path)));
                }
            }

            _duplicateScan = new DuplicateScan(candidates, ExplorerProject.HashOf, settings.MinimumDuplicateBytes);
            _phase = Phase.Duplicates;
        }

        private void Finish()
        {
            EditorApplication.update -= Tick;
            var settings = ProjectExplorerSettings.instance;
            var filters = settings.CreateFilters();
            var roots = ExplorerProject.SceneRoots(_scannedAssets, settings.EverySceneIsUsed);

            var result = new Result
            {
                Graph = _graphScan.Graph,
                AssetCount = _scannedAssets.Count,
                Seconds = _timer.Elapsed.TotalSeconds,
                Finished = DateTime.Now,
                EverySceneIsUsed = settings.EverySceneIsUsed,
                BuildSceneCount = roots.Count,
                Groups = _duplicateScan.Groups,
                Unused = UnusedAssetFinder.Find(_scannedAssets, _graphScan.Graph, roots, filters),
            };

            foreach (var path in result.Unused)
            {
                result.Sizes[path] = ExplorerProject.SizeOf(path);
            }

            s_result = result;
            _phase = Phase.Idle;
            _graphScan = null;
            _duplicateScan = null;
            RefreshAll();
        }

        private void RefreshAll()
        {
            var scanning = _phase != Phase.Idle;
            _scanButton.SetEnabled(!scanning);
            _cancelButton.SetEnabled(scanning);
            _progress.style.display = scanning ? DisplayStyle.Flex : DisplayStyle.None;

            if (scanning)
            {
                _status.text = "Scanning. You can keep working; it takes a few editor ticks at a time.";
            }
            else if (s_result == null)
            {
                _status.text = "Not scanned yet.";
            }
            else
            {
                _status.text = $"Scanned {s_result.AssetCount} assets in {s_result.Seconds:0.0}s at {s_result.Finished:HH:mm}. Scan again after you change assets.";
            }

            var tabs = _page.Q<VisualElement>("tabs");
            tabs.Clear();
            AddTab(tabs, Tab.UsedBy, "Used by");
            AddTab(tabs, Tab.Unused, "Unused" + (s_result != null ? " (" + s_result.Unused.Count + ")" : string.Empty));
            AddTab(tabs, Tab.Duplicates, "Duplicates" + (s_result != null ? " (" + s_result.Groups.Count + ")" : string.Empty));

            RebuildBody();
        }

        private void AddTab(VisualElement tabs, Tab tab, string text)
        {
            var button = new Button(() =>
            {
                _tab = tab;
                _shown = PageSize;
                RefreshAll();
            })
            {
                text = text,
            };
            button.AddToClassList("pe-tab");
            if (_tab == tab)
            {
                button.AddToClassList("pe-tab--active");
            }

            tabs.Add(button);
        }

        private void RebuildBody()
        {
            _body.Clear();
            if (_phase != Phase.Idle)
            {
                return;
            }

            if (s_result == null)
            {
                _body.Add(new HelpBox("Press Scan project to read the references and the content of every asset in Assets/.", HelpBoxMessageType.Info));
                return;
            }

            switch (_tab)
            {
                case Tab.UsedBy:
                    BuildUsedBy();
                    break;
                case Tab.Unused:
                    BuildUnused();
                    break;
                default:
                    BuildDuplicates();
                    break;
            }
        }

        private void BuildUsedBy()
        {
            var active = Selection.activeObject;
            var path = active == null ? string.Empty : AssetDatabase.GetAssetPath(active);
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path))
            {
                _body.Add(new HelpBox("Select an asset in the Project window to see what uses it and what it uses.", HelpBoxMessageType.Info));
                return;
            }

            _body.Add(MakeLabel(path, "pe-section"));
            if (!s_result.Graph.Contains(path))
            {
                _body.Add(MakeLabel("This asset is not in the last scan. It may be new, or outside Assets/. Scan again.", "pe-note"));
                return;
            }

            var usedBy = SortedCopy(s_result.Graph.UsedBy(path));
            _body.Add(MakeLabel("Used by (" + usedBy.Count + ")", "pe-section"));
            if (usedBy.Count == 0)
            {
                _body.Add(MakeLabel("Nothing in the project references this asset directly.", "pe-note"));
            }

            AddAssetRows(usedBy);

            var uses = SortedCopy(s_result.Graph.Uses(path));
            _body.Add(MakeLabel("Uses (" + uses.Count + ")", "pe-section"));
            if (uses.Count == 0)
            {
                _body.Add(MakeLabel("This asset does not reference anything.", "pe-note"));
            }

            AddAssetRows(uses);
        }

        private void AddAssetRows(List<string> paths)
        {
            for (var i = 0; i < paths.Count && i < _shown; i++)
            {
                AddRow(paths[i], null, false, null);
            }

            AddMore(paths.Count);
        }

        private void BuildUnused()
        {
            if (!s_result.EverySceneIsUsed && s_result.BuildSceneCount == 0)
            {
                _body.Add(new HelpBox("No scene is enabled in Build Settings, so nothing can be reached and every asset looks unused. Enable your scenes, or turn on 'Every scene counts as used' in Project Settings > Studio > Project Explorer.", HelpBoxMessageType.Warning));
            }

            _body.Add(MakeLabel(
                "Assets that no scene reaches. Assets loaded by name from code or by Addressables look unused unless they sit in a Resources folder or under 'Always in use' in the settings.",
                "pe-note"));

            var search = new ToolbarSearchField { value = _filter };
            search.RegisterValueChangedCallback(evt =>
            {
                _filter = evt.newValue ?? string.Empty;
                _shown = PageSize;
                RebuildBody();
            });
            _body.Add(search);

            var matches = Filter(s_result.Unused, _filter);
            long total = 0;
            foreach (var path in matches)
            {
                total += SizeOf(path);
            }

            _body.Add(MakeLabel($"{matches.Count} unused asset(s), {ExplorerFormat.Size(total)}.", "pe-section"));

            if (matches.Count > 0)
            {
                var trashAll = new Button(() => TrashMany(matches, "unused assets")) { text = "Move all " + matches.Count + " to the trash" };
                trashAll.AddToClassList("pe-more");
                _body.Add(trashAll);
            }

            for (var i = 0; i < matches.Count && i < _shown; i++)
            {
                var path = matches[i];
                AddRow(path, ExplorerFormat.Size(SizeOf(path)), true, () => TrashMany(new List<string> { path }, "unused asset"));
            }

            AddMore(matches.Count);
        }

        private void BuildDuplicates()
        {
            _body.Add(MakeLabel(
                "Files with exactly the same content. Keep one and point the references at it by hand: Studio does not merge them, because that would change your scenes and prefabs.",
                "pe-note"));

            var groups = s_result.Groups;
            if (groups.Count == 0)
            {
                _body.Add(MakeLabel("No duplicate files found.", "pe-section"));
                return;
            }

            long wasted = 0;
            foreach (var group in groups)
            {
                wasted += group.WastedBytes;
            }

            _body.Add(MakeLabel($"{groups.Count} group(s) of duplicates, {ExplorerFormat.Size(wasted)} wasted.", "pe-section"));

            for (var i = 0; i < groups.Count && i < _shown; i++)
            {
                AddGroup(groups[i]);
            }

            AddMore(groups.Count);
        }

        private void AddGroup(DuplicateGroup group)
        {
            var box = new VisualElement();
            box.AddToClassList("pe-group");
            _body.Add(box);

            box.Add(MakeLabel(
                $"{group.Paths.Count} copies of {ExplorerFormat.NameOf(group.Paths[0])}, {ExplorerFormat.Size(group.Size)} each, {ExplorerFormat.Size(group.WastedBytes)} wasted",
                "pe-section"));

            var mostUsed = group.Paths[0];
            var mostUsers = -1;
            foreach (var path in group.Paths)
            {
                var users = s_result.Graph.UsedBy(path).Count;
                if (users > mostUsers)
                {
                    mostUsers = users;
                    mostUsed = path;
                }
            }

            foreach (var path in group.Paths)
            {
                var users = s_result.Graph.UsedBy(path).Count;
                var meta = "used by " + users + (path == mostUsed ? " (suggested to keep)" : string.Empty);
                AddRow(path, meta, false, () => TrashMany(new List<string> { path }, "duplicate"), box);
            }
        }

        private void AddRow(string path, string info, bool infoIsSize, Action trash, VisualElement parent = null)
        {
            var row = new VisualElement();
            row.AddToClassList("pe-row");
            row.tooltip = path;
            row.Add(MakeLabel(ExplorerFormat.NameOf(path), "pe-row__name"));
            row.Add(MakeLabel(ExplorerFormat.FolderOf(path), "pe-row__meta"));
            if (!string.IsNullOrEmpty(info))
            {
                row.Add(MakeLabel(info, infoIsSize ? "pe-row__size" : "pe-row__meta"));
            }

            row.Add(new Button(() => ExplorerProject.Ping(path)) { text = "Ping" });
            if (trash != null)
            {
                row.Add(new Button(trash) { text = "Trash" });
            }

            (parent ?? _body).Add(row);
        }

        private void AddMore(int total)
        {
            if (total <= _shown)
            {
                return;
            }

            var more = new Button(() =>
            {
                _shown += PageSize;
                RebuildBody();
            })
            {
                text = $"Show more ({total - _shown} left)",
            };
            more.AddToClassList("pe-more");
            _body.Add(more);
        }

        private void TrashMany(List<string> paths, string what)
        {
            long total = 0;
            foreach (var path in paths)
            {
                total += SizeOf(path);
            }

            var confirmed = EditorUtility.DisplayDialog(
                "Move to the trash",
                $"Move {paths.Count} {what} ({ExplorerFormat.Size(total)}) to the system trash? You can restore them from the trash, but this cannot be undone with Ctrl+Z, and anything that loads them by name will stop working.",
                "Move to trash",
                "Cancel");
            if (!confirmed)
            {
                return;
            }

            var moved = 0;
            foreach (var path in new List<string>(paths))
            {
                if (ExplorerProject.Trash(path))
                {
                    moved++;
                    s_result.Unused.Remove(path);
                }
                else
                {
                    StudioLog.Warning("Could not move '" + path + "' to the trash.");
                }
            }

            StudioLog.Info($"Moved {moved} of {paths.Count} asset(s) to the trash. Scan again to refresh the results.");
            RefreshAll();
        }

        private static long SizeOf(string path)
        {
            return s_result.Sizes.TryGetValue(path, out var size) ? size : ExplorerProject.SizeOf(path);
        }

        private static List<string> SortedCopy(IReadOnlyCollection<string> paths)
        {
            var list = new List<string>(paths);
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        private static List<string> Filter(List<string> paths, string filter)
        {
            if (string.IsNullOrWhiteSpace(filter))
            {
                return new List<string>(paths);
            }

            var words = filter.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var result = new List<string>();
            foreach (var path in paths)
            {
                var matches = true;
                foreach (var word in words)
                {
                    if (path.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        matches = false;
                        break;
                    }
                }

                if (matches)
                {
                    result.Add(path);
                }
            }

            return result;
        }

        private static Label MakeLabel(string text, params string[] classes)
        {
            var label = new Label(text);
            foreach (var name in classes)
            {
                label.AddToClassList(name);
            }

            return label;
        }
    }
}
