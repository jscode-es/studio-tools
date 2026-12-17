using System.Collections.Generic;
using System.IO;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>
    /// Shows what makes a build big. Pick a saved build, look at its size by category, folder, asset and output file, and
    /// compare it with another build to see what grew.
    /// </summary>
    public sealed class BuildSizeWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.build/Editor/Size/BuildSize.uss";
        private const int PageSize = 100;

        private enum Tab
        {
            Categories,
            Folders,
            Assets,
            Files,
            Changes,
        }

        private List<BuildSizeReport> _reports = new List<BuildSizeReport>();
        private string _selectedId;
        private string _baseId;
        private Tab _tab = Tab.Categories;
        private string _filter = string.Empty;
        private int _folderDepth = 3;
        private int _shown = PageSize;

        private VisualElement _page;
        private VisualElement _body;

        [MenuItem(StudioMenuPaths.BuildDeploy + "Build Size", false, StudioMenuPriority.BuildDeploy + 1)]
        public static void Open()
        {
            var window = GetWindow<BuildSizeWindow>();
            window.titleContent = new GUIContent("Build Size");
            window.minSize = new Vector2(420f, 340f);
            window.Show();
        }

        private BuildSizeReport Selected => Find(_selectedId);

        private BuildSizeReport Base => string.IsNullOrEmpty(_baseId) || _baseId == _selectedId ? null : Find(_baseId);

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

            Reload();
        }

        private void OnFocus()
        {
            if (_page != null)
            {
                Reload();
            }
        }

        private void Reload()
        {
            _reports = BuildSizeStore.LoadAll();
            if (Find(_selectedId) == null)
            {
                _selectedId = _reports.Count > 0 ? _reports[0].id : null;
            }

            if (Find(_baseId) == null)
            {
                _baseId = null;
            }

            Rebuild();
        }

        private BuildSizeReport Find(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            foreach (var report in _reports)
            {
                if (report.id == id)
                {
                    return report;
                }
            }

            return null;
        }

        private void Rebuild()
        {
            _page.Clear();
            _page.Add(MakeLabel("Build Size", "studio-title"));
            _page.Add(MakeLabel(
                "What makes a build big. Every successful build made with the Build Manager saves its sizes here; pick one and compare it with another to see what grew.",
                "studio-subtitle"));

            if (_reports.Count == 0)
            {
                _page.Add(new HelpBox(
                    "No build sizes yet. Make a build with Studio > Build and Deploy > Build Manager and its sizes will show up here.",
                    HelpBoxMessageType.Info));
                var refresh = new Button(Reload) { text = "Refresh" };
                refresh.AddToClassList("bsz-more");
                _page.Add(refresh);
                return;
            }

            _page.Add(BuildToolbar());
            _body = new VisualElement();
            _page.Add(_body);
            RebuildBody();
        }

        private VisualElement BuildToolbar()
        {
            var bar = new VisualElement();
            bar.AddToClassList("bsz-bar");

            var labels = new List<string>();
            for (var i = 0; i < _reports.Count; i++)
            {
                labels.Add(DescribeForPicker(i, _reports[i]));
            }

            var selectedIndex = IndexOf(_selectedId);
            var build = new DropdownField("Build", labels, selectedIndex);
            build.AddToClassList("bsz-dropdown");
            build.RegisterValueChangedCallback(_ =>
            {
                _selectedId = _reports[build.index].id;
                _shown = PageSize;
                Rebuild();
            });
            bar.Add(build);

            var baseChoices = new List<string> { "None" };
            baseChoices.AddRange(labels);
            var baseIndex = string.IsNullOrEmpty(_baseId) ? 0 : IndexOf(_baseId) + 1;
            var compare = new DropdownField("Compare with", baseChoices, baseIndex);
            compare.AddToClassList("bsz-dropdown");
            compare.RegisterValueChangedCallback(_ =>
            {
                _baseId = compare.index <= 0 ? null : _reports[compare.index - 1].id;
                if (_baseId == null && _tab == Tab.Changes)
                {
                    _tab = Tab.Categories;
                }
                else if (_baseId != null)
                {
                    _tab = Tab.Changes;
                }

                _shown = PageSize;
                Rebuild();
            });
            bar.Add(compare);

            bar.Add(new Button(Reload) { text = "Refresh" });
            bar.Add(new Button(ExportCsv) { text = "Export CSV" });
            bar.Add(new Button(DeleteSelected) { text = "Delete" });
            return bar;
        }

        private void RebuildBody()
        {
            _body.Clear();
            var report = Selected;
            if (report == null)
            {
                return;
            }

            var comparison = Base == null ? null : BuildSizeComparer.Compare(Base, report);
            _body.Add(MakeLabel(Summary(report, comparison), "bsz-summary"));
            _body.Add(BuildTabs(comparison != null));

            if (_tab == Tab.Folders)
            {
                var depth = new IntegerField("Folder depth") { value = _folderDepth };
                depth.RegisterValueChangedCallback(evt =>
                {
                    _folderDepth = Mathf.Clamp(evt.newValue, 1, 8);
                    RebuildBody();
                });
                _body.Add(depth);
            }

            if (_tab == Tab.Assets || _tab == Tab.Changes)
            {
                var search = new ToolbarSearchField { value = _filter };
                search.RegisterValueChangedCallback(evt =>
                {
                    _filter = evt.newValue ?? string.Empty;
                    _shown = PageSize;
                    RebuildBody();
                });
                _body.Add(search);
            }

            if (report.IsTruncated && _tab != Tab.Files)
            {
                _body.Add(MakeLabel(
                    $"The list keeps the {BuildSizeAnalyzer.DefaultMaxAssets} largest assets. {report.omittedCount} smaller ones ({BuildReportFormat.Size(report.omittedBytes)}) are counted in the totals only.",
                    "bsz-note"));
            }

            switch (_tab)
            {
                case Tab.Categories:
                    ShowCategories(report);
                    break;
                case Tab.Folders:
                    ShowGroups(BuildSizeAnalyzer.ByFolder(report, _folderDepth), report.totalBytes);
                    break;
                case Tab.Assets:
                    ShowAssets(report);
                    break;
                case Tab.Files:
                    ShowFiles(report);
                    break;
                case Tab.Changes:
                    ShowChanges(comparison);
                    break;
            }
        }

        private VisualElement BuildTabs(bool canCompare)
        {
            var tabs = new VisualElement();
            tabs.AddToClassList("bsz-tabs");
            AddTab(tabs, Tab.Categories, "Categories");
            AddTab(tabs, Tab.Folders, "Folders");
            AddTab(tabs, Tab.Assets, "Assets");
            AddTab(tabs, Tab.Files, "Files");
            if (canCompare)
            {
                AddTab(tabs, Tab.Changes, "Changes");
            }
            else if (_tab == Tab.Changes)
            {
                _tab = Tab.Categories;
            }

            return tabs;
        }

        private void AddTab(VisualElement tabs, Tab tab, string text)
        {
            var button = new Button(() =>
            {
                _tab = tab;
                _shown = PageSize;
                RebuildBody();
            })
            {
                text = text,
            };
            button.AddToClassList("bsz-tab");
            if (_tab == tab)
            {
                button.AddToClassList("bsz-tab--active");
            }

            tabs.Add(button);
        }

        private void ShowCategories(BuildSizeReport report)
        {
            var groups = BuildSizeAnalyzer.ByCategory(report);
            var max = report.OtherBytes;
            foreach (var group in groups)
            {
                max = System.Math.Max(max, group.Bytes);
            }

            AddRow("Engine, code and other data", report.OtherBytes, max, BuildSizeText.Share(report.OtherBytes, report.totalBytes), BuildReportFormat.Size(report.OtherBytes), null);
            foreach (var group in groups)
            {
                AddRow(group.Name, group.Bytes, max, BuildSizeText.Share(group.Bytes, report.totalBytes), BuildReportFormat.Size(group.Bytes), null, group.Count + " asset(s)");
            }
        }

        private void ShowGroups(List<BuildSizeGroup> groups, long total)
        {
            var max = groups.Count > 0 ? groups[0].Bytes : 0L;
            for (var i = 0; i < groups.Count && i < _shown; i++)
            {
                var group = groups[i];
                AddRow(group.Name, group.Bytes, max, BuildSizeText.Share(group.Bytes, total), BuildReportFormat.Size(group.Bytes), null, group.Count + " asset(s)");
            }

            AddMore(groups.Count);
        }

        private void ShowAssets(BuildSizeReport report)
        {
            var assets = BuildSizeAnalyzer.Filter(report, _filter);
            var max = assets.Count > 0 ? assets[0].bytes : 0L;
            for (var i = 0; i < assets.Count && i < _shown; i++)
            {
                var asset = assets[i];
                AddRow(asset.path, asset.bytes, max, BuildSizeText.Share(asset.bytes, report.totalBytes), BuildReportFormat.Size(asset.bytes), null, asset.type);
            }

            if (assets.Count == 0)
            {
                _body.Add(MakeLabel("No assets match the filter.", "bsz-note"));
            }

            AddMore(assets.Count);
        }

        private void ShowFiles(BuildSizeReport report)
        {
            if (report.files.Count == 0)
            {
                _body.Add(MakeLabel("This report has no output files.", "bsz-note"));
                return;
            }

            var max = report.files[0].bytes;
            for (var i = 0; i < report.files.Count && i < _shown; i++)
            {
                var file = report.files[i];
                AddRow(file.path, file.bytes, max, BuildSizeText.Share(file.bytes, report.totalBytes), BuildReportFormat.Size(file.bytes), null, file.role);
            }

            AddMore(report.files.Count);
        }

        private void ShowChanges(BuildSizeComparison comparison)
        {
            if (comparison == null)
            {
                return;
            }

            if (comparison.IsApproximate)
            {
                _body.Add(MakeLabel("One of the two lists was cut to the largest assets, so a small asset may show as added or removed.", "bsz-note"));
            }

            long max = 0;
            foreach (var category in comparison.Categories)
            {
                max = System.Math.Max(max, System.Math.Abs(category.Delta));
            }

            foreach (var asset in comparison.Assets)
            {
                max = System.Math.Max(max, System.Math.Abs(asset.Delta));
            }

            _body.Add(MakeLabel("By category", "studio-subtitle"));
            foreach (var category in comparison.Categories)
            {
                AddRow(category.Category, category.Delta, max, string.Empty, BuildSizeText.Delta(category.Delta), category.Delta > 0 ? "bsz-row__bar--grew" : "bsz-row__bar--shrank");
            }

            if (comparison.Categories.Count == 0)
            {
                _body.Add(MakeLabel("No category changed size.", "bsz-note"));
            }

            _body.Add(MakeLabel("By asset", "studio-subtitle"));
            var words = BuildSizeAnalyzer.SplitWords(_filter);
            var matches = new List<BuildSizeDelta>();
            foreach (var asset in comparison.Assets)
            {
                if (BuildSizeAnalyzer.Matches(words, asset.Path, asset.Type, asset.Change.ToString()))
                {
                    matches.Add(asset);
                }
            }

            for (var i = 0; i < matches.Count && i < _shown; i++)
            {
                var asset = matches[i];
                AddRow(
                    asset.Path,
                    asset.Delta,
                    max,
                    asset.Change.ToString(),
                    BuildSizeText.Delta(asset.Delta),
                    asset.Delta > 0 ? "bsz-row__bar--grew" : "bsz-row__bar--shrank",
                    asset.Type);
            }

            if (matches.Count == 0)
            {
                _body.Add(MakeLabel("No asset changed size.", "bsz-note"));
            }

            AddMore(matches.Count);
        }

        private void AddRow(string name, long bytes, long max, string meta, string size, string barClass, string tooltipExtra = null)
        {
            var row = new VisualElement();
            row.AddToClassList("bsz-row");
            row.tooltip = string.IsNullOrEmpty(tooltipExtra) ? name : name + " (" + tooltipExtra + ")";

            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.AddToClassList("bsz-row__bar");
            if (!string.IsNullOrEmpty(barClass))
            {
                bar.AddToClassList(barClass);
            }

            var percent = max > 0 ? Mathf.Clamp(Mathf.Abs(bytes) * 100f / max, 0.5f, 100f) : 0f;
            bar.style.width = new Length(percent, LengthUnit.Percent);
            row.Add(bar);

            row.Add(MakeLabel(name, "bsz-row__name"));
            row.Add(MakeLabel(meta, "bsz-row__meta"));
            row.Add(MakeLabel(size, "bsz-row__size"));
            _body.Add(row);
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
            more.AddToClassList("bsz-more");
            _body.Add(more);
        }

        private string Summary(BuildSizeReport report, BuildSizeComparison comparison)
        {
            var text =
                $"{BuildSizeText.Label(report)}: {BuildReportFormat.Size(report.totalBytes)} in total. " +
                $"Packed assets {BuildReportFormat.Size(report.assetBytes)}, engine and code {BuildReportFormat.Size(report.OtherBytes)}. {report.platform}, {report.finishedUtc}.";
            if (comparison != null)
            {
                text += $"\nCompared with {BuildSizeText.Label(comparison.Before)}: {BuildSizeText.Delta(comparison.TotalDelta)} ({BuildSizeText.Percent(comparison.TotalDeltaPercent)}).";
            }

            return text;
        }

        private void ExportCsv()
        {
            var report = Selected;
            if (report == null)
            {
                return;
            }

            var comparison = Base == null ? null : BuildSizeComparer.Compare(Base, report);
            var changes = _tab == Tab.Changes && comparison != null;
            var defaultName = BuildSizeStore.Sanitize(report.profileName) + "-b" + report.buildNumber + (changes ? "-changes" : "-assets");
            var path = EditorUtility.SaveFilePanel("Export build size", string.Empty, defaultName, "csv");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            File.WriteAllText(path, changes ? BuildSizeText.ChangesCsv(comparison) : BuildSizeText.AssetsCsv(report));
            StudioLog.Info("Build size exported to " + path);
        }

        private void DeleteSelected()
        {
            var report = Selected;
            if (report == null)
            {
                return;
            }

            var confirmed = EditorUtility.DisplayDialog(
                "Delete build size report",
                $"Delete the saved sizes of {BuildSizeText.Label(report)}? The build itself is not touched.",
                "Delete",
                "Cancel");
            if (!confirmed)
            {
                return;
            }

            BuildSizeStore.Delete(report);
            _selectedId = null;
            Reload();
        }

        private int IndexOf(string id)
        {
            for (var i = 0; i < _reports.Count; i++)
            {
                if (_reports[i].id == id)
                {
                    return i;
                }
            }

            return 0;
        }

        private static string DescribeForPicker(int index, BuildSizeReport report)
        {
            return (index + 1) + ". " + BuildSizeText.Label(report) + " - " + BuildReportFormat.Size(report.totalBytes) + " - " + report.finishedUtc;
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
