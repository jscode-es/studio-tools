using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Localization
{
    /// <summary>
    /// Shows how complete each language is, searches the keys, imports and exports CSV for translators and finds
    /// the texts of the open scenes that are not localized. The tables themselves are edited with the Unity
    /// Localization package.
    /// </summary>
    public sealed class LocalizationWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.localization/Editor/LocalizationWindow.uss";
        private const int MaxRows = 150;
        private const string AllTables = "All tables";
        private const string AllLanguages = "All languages";

        private enum Tab
        {
            Languages,
            Keys,
            Csv,
            Scene
        }

        private Tab _tab;
        private VisualElement _tabBar;
        private VisualElement _content;
        private List<TableSnapshot> _tables = new List<TableSnapshot>();
        private bool _refreshQueued;

        private string _languageFilter = AllLanguages;
        private string _search = string.Empty;
        private string _tableFilter = AllTables;
        private bool _unusedOnly;
        private UnusedKeyScan _scan;
        private float _scanProgress;
        private HashSet<string> _unused;

        private string _csvTable = string.Empty;
        private bool _semicolon;
        private bool _addNewKeys;
        private string _csvPath = string.Empty;
        private string _csvText = string.Empty;
        private CsvImportPlan _plan;
        private string _csvMessage = string.Empty;

        private List<UnlocalizedText> _sceneTexts;

        [MenuItem(StudioMenuPaths.Localization + "Localization", false, StudioMenuPriority.Localization)]
        public static void Open()
        {
            var window = GetWindow<LocalizationWindow>();
            window.titleContent = new GUIContent("Localization");
            window.minSize = new Vector2(400f, 460f);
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

            page.Add(MakeLabel("Localization", "studio-title"));
            page.Add(MakeLabel("Language status, CSV for translators, key search and untranslated texts, on top of the Unity Localization package.", "studio-subtitle"));

            _tabBar = new VisualElement();
            _tabBar.AddToClassList("sloc-tabs");
            page.Add(_tabBar);
            _content = new VisualElement();
            page.Add(_content);

            Reload();
        }

        private void OnDisable()
        {
            if (_scan != null)
            {
                _scan.Cancel();
                _scan = null;
            }
        }

        private void OnProjectChange()
        {
            if (_refreshQueued || _content == null)
            {
                return;
            }

            _refreshQueued = true;
            EditorApplication.delayCall += () =>
            {
                _refreshQueued = false;
                if (this != null && _content != null && (_scan == null || !_scan.IsRunning))
                {
                    Reload();
                }
            };
        }

        private void Reload()
        {
            _tables = LocalizationProject.Load();
            ShowTab(_tab);
        }

        private void ShowTab(Tab tab)
        {
            _tab = tab;
            RebuildTabBar();
            _content.Clear();

            if (_tables.Count == 0)
            {
                _content.Add(BuildEmptyState());
                return;
            }

            switch (tab)
            {
                case Tab.Languages:
                    BuildLanguages();
                    break;
                case Tab.Keys:
                    BuildKeys();
                    break;
                case Tab.Csv:
                    BuildCsv();
                    break;
                default:
                    BuildScene();
                    break;
            }
        }

        private void RebuildTabBar()
        {
            _tabBar.Clear();
            AddTab(Tab.Languages, "Languages");
            AddTab(Tab.Keys, "Keys");
            AddTab(Tab.Csv, "CSV");
            AddTab(Tab.Scene, "Scene texts");
            _tabBar.Add(new Button(Reload) { text = "Refresh" });
        }

        private void AddTab(Tab tab, string title)
        {
            var button = new Button(() => ShowTab(tab)) { text = title };
            button.EnableInClassList("sloc-tab--active", tab == _tab);
            _tabBar.Add(button);
        }

        private VisualElement BuildEmptyState()
        {
            var holder = new VisualElement();
            holder.Add(new StudioEmptyState(
                "No string tables yet",
                "Create one in Window > Asset Management > Localization Tables, add your languages in the Localization settings, and come back."));
            var row = new VisualElement();
            row.AddToClassList("sloc-row");
            row.Add(new Button(() => SettingsService.OpenProjectSettings("Project/Localization")) { text = "Open Localization settings" });
            holder.Add(row);
            return holder;
        }

        // ---- Languages ----

        private void BuildLanguages()
        {
            var sets = Sets();
            var statuses = TranslationAnalyzer.GetStatus(sets);
            _content.Add(MakeLabel(_tables.Count + " table(s), " + statuses.Count + " language(s). Percent = keys with a text.", "sloc-notice"));

            for (var i = 0; i < statuses.Count; i++)
            {
                _content.Add(BuildLanguageRow(statuses[i]));
            }

            _content.Add(MakeLabel("Texts to translate", "sloc-section-title"));
            var choices = new List<string> { AllLanguages };
            for (var i = 0; i < statuses.Count; i++)
            {
                choices.Add(statuses[i].Code);
            }

            if (!choices.Contains(_languageFilter))
            {
                _languageFilter = AllLanguages;
            }

            var list = new VisualElement();
            var dropdown = new DropdownField("Language", choices, choices.IndexOf(_languageFilter));
            dropdown.RegisterValueChangedCallback(evt =>
            {
                _languageFilter = evt.newValue;
                FillProblems(list);
            });
            _content.Add(dropdown);
            _content.Add(list);
            FillProblems(list);
        }

        private static VisualElement BuildLanguageRow(LanguageStatus status)
        {
            var row = new VisualElement();
            row.AddToClassList("sloc-language");
            row.Add(MakeLabel(status.Code, "sloc-language__code"));

            var percent = status.Percent;
            var bar = new ProgressBar
            {
                value = percent,
                title = percent.ToString("0", CultureInfo.InvariantCulture) + "%"
            };
            bar.AddToClassList("sloc-language__bar");
            row.Add(bar);

            var detail = status.Translated + "/" + status.Total;
            if (status.Missing > 0)
            {
                detail += ", " + status.Missing + " missing";
            }

            if (status.Empty > 0)
            {
                detail += ", " + status.Empty + " empty";
            }

            row.Add(MakeLabel(detail, "sloc-language__detail"));
            return row;
        }

        private void FillProblems(VisualElement list)
        {
            list.Clear();
            var only = _languageFilter == AllLanguages ? null : _languageFilter;
            var problems = TranslationAnalyzer.FindProblems(Sets(), only);
            if (problems.Count == 0)
            {
                list.Add(MakeLabel("Nothing to translate.", "sloc-notice"));
                return;
            }

            var shown = Math.Min(problems.Count, MaxRows);
            for (var i = 0; i < shown; i++)
            {
                var problem = problems[i];
                var table = FindTable(problem.Table);
                var kind = problem.Kind == TranslationProblemKind.Missing ? "missing" : "empty";
                list.Add(BuildItem(problem.Key, problem.Table + " · " + problem.Language + " · " + kind, table, true));
            }

            if (problems.Count > shown)
            {
                list.Add(MakeLabel("Showing " + shown + " of " + problems.Count + ". Export a CSV to see them all.", "sloc-notice"));
            }
        }

        // ---- Keys ----

        private void BuildKeys()
        {
            var bar = new VisualElement();
            bar.AddToClassList("sloc-row");
            var search = new ToolbarSearchField { value = _search };
            search.AddToClassList("sloc-grow");
            bar.Add(search);

            var choices = new List<string> { AllTables };
            for (var i = 0; i < _tables.Count; i++)
            {
                choices.Add(_tables[i].Name);
            }

            if (!choices.Contains(_tableFilter))
            {
                _tableFilter = AllTables;
            }

            var tableDropdown = new DropdownField(choices, choices.IndexOf(_tableFilter));
            bar.Add(tableDropdown);
            _content.Add(bar);

            var scanRow = new VisualElement();
            scanRow.AddToClassList("sloc-row");
            var scanLabel = MakeLabel(ScanDescription(), "sloc-notice");
            var scanButton = new Button { text = "Find unused keys" };
            var unusedToggle = new Toggle("Unused only") { value = _unusedOnly };
            unusedToggle.SetEnabled(_unused != null);
            scanRow.Add(scanButton);
            scanRow.Add(unusedToggle);
            scanRow.Add(scanLabel);
            _content.Add(scanRow);

            var list = new VisualElement();
            _content.Add(list);

            search.RegisterValueChangedCallback(evt =>
            {
                _search = evt.newValue ?? string.Empty;
                FillKeys(list);
            });
            tableDropdown.RegisterValueChangedCallback(evt =>
            {
                _tableFilter = evt.newValue;
                FillKeys(list);
            });
            unusedToggle.RegisterValueChangedCallback(evt =>
            {
                _unusedOnly = evt.newValue;
                FillKeys(list);
            });
            scanButton.clicked += () => StartScan(scanLabel, unusedToggle, list);

            FillKeys(list);
        }

        private string ScanDescription()
        {
            if (_unused == null)
            {
                return "Searches scenes, prefabs, assets and scripts for keys nothing refers to.";
            }

            return _unused.Count == 0
                ? "Every key is referenced."
                : _unused.Count + " key(s) appear unused. Keys built in code can look unused.";
        }

        private void StartScan(Label label, Toggle toggle, VisualElement list)
        {
            if (_scan != null && _scan.IsRunning)
            {
                return;
            }

            label.text = "Scanning...";
            _scan = new UnusedKeyScan(
                _tables,
                progress => label.text = "Scanning... " + (progress * 100f).ToString("0", CultureInfo.InvariantCulture) + "%",
                unused =>
                {
                    _unused = new HashSet<string>(StringComparer.Ordinal);
                    for (var i = 0; i < unused.Count; i++)
                    {
                        _unused.Add(UnusedId(unused[i].Table.Name, unused[i].Key));
                    }

                    label.text = ScanDescription();
                    toggle.SetEnabled(true);
                    FillKeys(list);
                });
            _scan.Start();
        }

        private static string UnusedId(string table, string key) => table + "\u0001" + key;

        private void FillKeys(VisualElement list)
        {
            list.Clear();
            var shown = 0;
            var total = 0;
            for (var t = 0; t < _tables.Count; t++)
            {
                var table = _tables[t];
                if (_tableFilter != AllTables && table.Name != _tableFilter)
                {
                    continue;
                }

                for (var k = 0; k < table.Set.Keys.Count; k++)
                {
                    var key = table.Set.Keys[k];
                    if (_unusedOnly && _unused != null && !_unused.Contains(UnusedId(table.Name, key)))
                    {
                        continue;
                    }

                    var texts = TextsOf(table.Set, key);
                    if (!KeyFilter.Matches(_search, key, texts))
                    {
                        continue;
                    }

                    total++;
                    if (shown >= MaxRows)
                    {
                        continue;
                    }

                    shown++;
                    var unused = _unused != null && _unused.Contains(UnusedId(table.Name, key));
                    list.Add(BuildItem(key, Preview(table.Set, key), table, unused));
                }
            }

            if (total == 0)
            {
                list.Add(MakeLabel("No keys match.", "sloc-notice"));
            }
            else if (total > shown)
            {
                list.Add(MakeLabel("Showing " + shown + " of " + total + ". Refine the search to see the rest.", "sloc-notice"));
            }
        }

        private static List<string> TextsOf(TranslationSet set, string key)
        {
            var texts = new List<string>(set.Languages.Count);
            for (var i = 0; i < set.Languages.Count; i++)
            {
                texts.Add(set.Get(set.Languages[i], key));
            }

            return texts;
        }

        private static string Preview(TranslationSet set, string key)
        {
            var builder = new StringBuilder();
            for (var i = 0; i < set.Languages.Count; i++)
            {
                var text = set.Get(set.Languages[i], key);
                if (string.IsNullOrEmpty(text))
                {
                    continue;
                }

                if (builder.Length > 0)
                {
                    builder.Append("  |  ");
                }

                builder.Append(set.Languages[i]).Append(": ").Append(text.Replace('\n', ' '));
            }

            return builder.ToString();
        }

        // ---- CSV ----

        private void BuildCsv()
        {
            _content.Add(MakeLabel("Send translators one CSV per table: a Key column and one column per language. Importing never erases a text: empty cells are ignored.", "sloc-notice"));

            var names = new List<string>();
            for (var i = 0; i < _tables.Count; i++)
            {
                names.Add(_tables[i].Name);
            }

            if (!names.Contains(_csvTable))
            {
                _csvTable = names[0];
            }

            var options = new VisualElement();
            options.AddToClassList("sloc-row");
            var tableDropdown = new DropdownField("Table", names, names.IndexOf(_csvTable));
            tableDropdown.RegisterValueChangedCallback(evt =>
            {
                _csvTable = evt.newValue;
                ClearImport();
                ShowTab(Tab.Csv);
            });
            options.Add(tableDropdown);

            var separators = new List<string> { "Comma (,)", "Semicolon (;)" };
            var separatorDropdown = new DropdownField("Separator", separators, _semicolon ? 1 : 0);
            separatorDropdown.tooltip = "Spreadsheets in some languages open a CSV correctly only with a semicolon.";
            separatorDropdown.RegisterValueChangedCallback(evt => _semicolon = evt.newValue == separators[1]);
            options.Add(separatorDropdown);
            _content.Add(options);

            _content.Add(MakeLabel("Export", "sloc-section-title"));
            var export = new VisualElement();
            export.AddToClassList("sloc-row");
            export.Add(new Button(ExportSelected) { text = "Export this table..." });
            export.Add(new Button(ExportAll) { text = "Export all tables..." });
            _content.Add(export);

            _content.Add(MakeLabel("Import", "sloc-section-title"));
            var import = new VisualElement();
            import.AddToClassList("sloc-row");
            import.Add(new Button(ChooseImportFile) { text = "Import into this table..." });
            var newKeys = new Toggle("Create keys that are not in the table") { value = _addNewKeys };
            newKeys.RegisterValueChangedCallback(evt =>
            {
                _addNewKeys = evt.newValue;
                if (_csvText.Length > 0)
                {
                    PlanImport();
                    ShowTab(Tab.Csv);
                }
            });
            import.Add(newKeys);
            _content.Add(import);

            BuildImportReport();
        }

        private void BuildImportReport()
        {
            if (_csvMessage.Length > 0)
            {
                _content.Add(MakeLabel(_csvMessage, "sloc-notice"));
            }

            if (_plan == null)
            {
                return;
            }

            if (_plan.HasError)
            {
                _content.Add(MakeLabel(Path.GetFileName(_csvPath) + ": " + _plan.Error, "sloc-notice sloc-problem"));
                return;
            }

            var summary = Path.GetFileName(_csvPath) + ": " + _plan.Changes.Count + " text(s) to write";
            if (_plan.NewKeys > 0)
            {
                summary += ", " + _plan.NewKeys + " new key(s)";
            }

            summary += ", " + _plan.Unchanged + " unchanged.";
            _content.Add(MakeLabel(summary, "sloc-notice"));

            if (_plan.UnknownLanguages.Count > 0)
            {
                _content.Add(MakeLabel("Ignored columns (the table has no such language): " + string.Join(", ", _plan.UnknownLanguages) + ".", "sloc-notice sloc-problem"));
            }

            var shown = Math.Min(_plan.Problems.Count, 20);
            for (var i = 0; i < shown; i++)
            {
                _content.Add(MakeLabel(_plan.Problems[i], "sloc-notice sloc-problem"));
            }

            if (_plan.Problems.Count > shown)
            {
                _content.Add(MakeLabel("... and " + (_plan.Problems.Count - shown) + " more skipped rows.", "sloc-notice"));
            }

            var previews = Math.Min(_plan.Changes.Count, 10);
            for (var i = 0; i < previews; i++)
            {
                var change = _plan.Changes[i];
                var old = change.OldText == null ? "(new)" : change.OldText.Replace('\n', ' ');
                _content.Add(BuildItem(change.Key, change.Language + ": " + old + " -> " + change.NewText.Replace('\n', ' '), null, false));
            }

            var apply = new Button(ApplyImport) { text = "Apply " + _plan.Changes.Count + " change(s)" };
            apply.SetEnabled(_plan.HasChanges);
            var row = new VisualElement();
            row.AddToClassList("sloc-row");
            row.Add(apply);
            row.Add(new Button(() =>
            {
                ClearImport();
                ShowTab(Tab.Csv);
            })
            { text = "Discard" });
            _content.Add(row);
        }

        private void ExportSelected()
        {
            var table = FindTable(_csvTable);
            if (table == null)
            {
                return;
            }

            var path = EditorUtility.SaveFilePanel("Export " + table.Name, string.Empty, table.Name + ".csv", "csv");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            WriteCsv(table, path);
            _csvMessage = "Exported " + table.Set.Keys.Count + " key(s) to " + path + ".";
            ShowTab(Tab.Csv);
        }

        private void ExportAll()
        {
            var folder = EditorUtility.SaveFolderPanel("Export every table to a folder", string.Empty, string.Empty);
            if (string.IsNullOrEmpty(folder))
            {
                return;
            }

            for (var i = 0; i < _tables.Count; i++)
            {
                WriteCsv(_tables[i], Path.Combine(folder, SafeFileName(_tables[i].Name) + ".csv"));
            }

            _csvMessage = "Exported " + _tables.Count + " table(s) to " + folder + ".";
            ShowTab(Tab.Csv);
        }

        private void WriteCsv(TableSnapshot table, string path)
        {
            File.WriteAllText(path, TranslationCsv.Export(table.Set, _semicolon ? ';' : ','), new UTF8Encoding(true));
        }

        private void ChooseImportFile()
        {
            var path = EditorUtility.OpenFilePanel("Import translations", string.Empty, "csv");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            _csvPath = path;
            _csvText = File.ReadAllText(path);
            _csvMessage = string.Empty;
            PlanImport();
            ShowTab(Tab.Csv);
        }

        private void PlanImport()
        {
            var table = FindTable(_csvTable);
            _plan = table == null ? null : TranslationCsv.Plan(table.Set, _csvText, _addNewKeys);
        }

        private void ApplyImport()
        {
            var table = FindTable(_csvTable);
            if (table == null || _plan == null || !_plan.HasChanges)
            {
                return;
            }

            var written = LocalizationProject.Apply(table, _plan);
            ClearImport();
            _csvMessage = "Wrote " + written + " text(s) into " + table.Name + ". Undo with Edit > Undo.";
            Reload();
        }

        private void ClearImport()
        {
            _plan = null;
            _csvText = string.Empty;
            _csvPath = string.Empty;
            _csvMessage = string.Empty;
        }

        private static string SafeFileName(string name)
        {
            var builder = new StringBuilder(name.Length);
            var invalid = Path.GetInvalidFileNameChars();
            for (var i = 0; i < name.Length; i++)
            {
                builder.Append(Array.IndexOf(invalid, name[i]) >= 0 ? '_' : name[i]);
            }

            return builder.ToString();
        }

        // ---- Scene texts ----

        private void BuildScene()
        {
            _content.Add(MakeLabel("Finds texts typed by hand in the open scenes: uGUI and TextMeshPro texts without a Localize String Event, and UI Toolkit labels written in a UXML that no Localized UI Text entry covers.", "sloc-notice"));
            var row = new VisualElement();
            row.AddToClassList("sloc-row");
            var list = new VisualElement();
            row.Add(new Button(() =>
            {
                _sceneTexts = SceneTextScanner.Find();
                FillSceneTexts(list);
            })
            { text = "Scan open scenes" });
            _content.Add(row);
            _content.Add(list);
            FillSceneTexts(list);
        }

        private void FillSceneTexts(VisualElement list)
        {
            list.Clear();
            if (_sceneTexts == null)
            {
                return;
            }

            if (_sceneTexts.Count == 0)
            {
                list.Add(MakeLabel("Every text of the open scenes is localized.", "sloc-notice"));
                return;
            }

            list.Add(MakeLabel(_sceneTexts.Count + " text(s) are not localized.", "sloc-notice"));
            var shown = Math.Min(_sceneTexts.Count, MaxRows);
            for (var i = 0; i < shown; i++)
            {
                var found = _sceneTexts[i];
                var item = BuildItem(found.Text, found.Kind + " · " + found.Path, null, true);
                item.RegisterCallback<ClickEvent>(evt =>
                {
                    if (found.Target != null)
                    {
                        Selection.activeGameObject = found.Target;
                        EditorGUIUtility.PingObject(found.Target);
                    }
                });
                list.Add(item);
            }

            if (_sceneTexts.Count > shown)
            {
                list.Add(MakeLabel("Showing " + shown + " of " + _sceneTexts.Count + ".", "sloc-notice"));
            }
        }

        // ---- Helpers ----

        private List<TranslationSet> Sets()
        {
            var sets = new List<TranslationSet>(_tables.Count);
            for (var i = 0; i < _tables.Count; i++)
            {
                sets.Add(_tables[i].Set);
            }

            return sets;
        }

        private TableSnapshot FindTable(string name)
        {
            for (var i = 0; i < _tables.Count; i++)
            {
                if (_tables[i].Name == name)
                {
                    return _tables[i];
                }
            }

            return null;
        }

        private static VisualElement BuildItem(string main, string side, TableSnapshot table, bool highlight)
        {
            var item = new VisualElement();
            item.AddToClassList("sloc-item");
            var mainLabel = MakeLabel(main, "sloc-item__main");
            mainLabel.EnableInClassList("sloc-problem", highlight);
            item.Add(mainLabel);
            item.Add(MakeLabel(side, "sloc-item__side"));
            if (table != null)
            {
                item.tooltip = "Click to select the table " + table.Name + " in the project.";
                item.RegisterCallback<ClickEvent>(evt =>
                {
                    Selection.activeObject = table.Collection;
                    EditorGUIUtility.PingObject(table.Collection);
                });
            }

            return item;
        }

        private static Label MakeLabel(string text, string classes)
        {
            var label = new Label(text);
            foreach (var name in classes.Split(' '))
            {
                label.AddToClassList(name);
            }

            return label;
        }
    }
}
