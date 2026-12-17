using System;
using System.Collections.Generic;
using System.Globalization;
using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.AnimationTools;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.AnimationTools
{
    /// <summary>
    /// Checks the project's Animator Controllers, edits animation events with a search, and applies import presets to
    /// many model files at once. It works on the native Animator and the native animation assets.
    /// </summary>
    public sealed class AnimationWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.animation/Editor/AnimationWindow.uss";
        private const int MaxRows = 120;

        private enum Tab
        {
            Controllers,
            Events,
            Import
        }

        private sealed class ClipEntry
        {
            public AnimationClip Clip;
            public List<ClipEventData> Events;
        }

        private Tab _tab;
        private VisualElement _tabBar;
        private VisualElement _content;

        private List<ControllerReport> _reports;
        private BudgetedLoop<string> _controllerLoop;
        private string _controllerStatus = string.Empty;
        private bool _problemsOnly = true;

        private List<ClipEntry> _clips;
        private BudgetedLoop<AnimationClip> _clipLoop;
        private string _clipStatus = string.Empty;
        private string _search = string.Empty;
        private AnimationClip _editClip;
        private List<ClipEventData> _editEvents;
        private string _eventMessage = string.Empty;

        private AnimationImportPreset _preset;
        private bool _wholeProject;
        private List<ImportChangeSet> _plan;
        private string _importMessage = string.Empty;

        [MenuItem(StudioMenuPaths.Animation + "Animation", false, StudioMenuPriority.Animation)]
        public static void Open()
        {
            var window = GetWindow<AnimationWindow>();
            window.titleContent = new GUIContent("Animation");
            window.minSize = new Vector2(420f, 480f);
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

            page.Add(MakeLabel("Animation", "studio-title"));
            page.Add(MakeLabel("Check Animator Controllers, edit animation events and apply import presets to model files.", "studio-subtitle"));

            _tabBar = new VisualElement();
            _tabBar.AddToClassList("sanim-tabs");
            page.Add(_tabBar);
            _content = new VisualElement();
            page.Add(_content);

            ShowTab(_tab);
        }

        private void OnDisable()
        {
            if (_controllerLoop != null)
            {
                _controllerLoop.Cancel();
            }

            if (_clipLoop != null)
            {
                _clipLoop.Cancel();
            }
        }

        private void ShowTab(Tab tab)
        {
            _tab = tab;
            _tabBar.Clear();
            AddTab(Tab.Controllers, "Controllers");
            AddTab(Tab.Events, "Events");
            AddTab(Tab.Import, "Import presets");
            _content.Clear();
            switch (tab)
            {
                case Tab.Controllers:
                    BuildControllers();
                    break;
                case Tab.Events:
                    BuildEvents();
                    break;
                default:
                    BuildImport();
                    break;
            }
        }

        private void AddTab(Tab tab, string title)
        {
            var button = new Button(() => ShowTab(tab)) { text = title };
            button.EnableInClassList("sanim-tab--active", tab == _tab);
            _tabBar.Add(button);
        }

        // ---- Controllers ----

        private void BuildControllers()
        {
            _content.Add(MakeLabel("Finds states without a clip, parameters nothing uses, missing parameters, conditions that can never be true, unreachable states, transitions with no condition and no Exit Time, and clips whose loop does not match the state name.", "sanim-notice"));

            var bar = new VisualElement();
            bar.AddToClassList("sanim-row");
            var status = MakeLabel(_controllerStatus, "sanim-notice");
            var list = new VisualElement();
            bar.Add(new Button(() => StartControllerScan(status, list)) { text = "Scan project" });
            bar.Add(new Button(() => CheckSelectedController(status, list)) { text = "Check selected controller" });
            var problems = new Toggle("Problems only") { value = _problemsOnly };
            problems.RegisterValueChangedCallback(evt =>
            {
                _problemsOnly = evt.newValue;
                FillReports(list);
            });
            bar.Add(problems);
            _content.Add(bar);
            _content.Add(status);
            _content.Add(list);
            FillReports(list);
        }

        private void StartControllerScan(Label status, VisualElement list)
        {
            if (_controllerLoop != null && _controllerLoop.IsRunning)
            {
                return;
            }

            status.text = "Scanning...";
            _controllerLoop = ControllerScan.Start(
                progress => status.text = "Scanning... " + (progress * 100f).ToString("0", CultureInfo.InvariantCulture) + "%",
                reports =>
                {
                    _reports = reports;
                    _controllerStatus = Summarise(reports);
                    status.text = _controllerStatus;
                    FillReports(list);
                });
        }

        private void CheckSelectedController(Label status, VisualElement list)
        {
            var controller = Selection.activeObject as AnimatorController;
            if (controller == null)
            {
                status.text = "Select an Animator Controller in the Project window first.";
                return;
            }

            var report = ControllerScan.Check(AssetDatabase.GetAssetPath(controller));
            _reports = new List<ControllerReport> { report };
            _controllerStatus = Summarise(_reports);
            status.text = _controllerStatus;
            FillReports(list);
        }

        private static string Summarise(List<ControllerReport> reports)
        {
            var errors = 0;
            var warnings = 0;
            for (var i = 0; i < reports.Count; i++)
            {
                errors += reports[i].Count(FindingSeverity.Error);
                warnings += reports[i].Count(FindingSeverity.Warning);
            }

            return reports.Count + " controller(s): " + errors + " error(s), " + warnings + " warning(s).";
        }

        private void FillReports(VisualElement list)
        {
            list.Clear();
            if (_reports == null)
            {
                return;
            }

            var shown = 0;
            var total = 0;
            for (var r = 0; r < _reports.Count; r++)
            {
                var report = _reports[r];
                if (_problemsOnly && report.Findings.Count == 0)
                {
                    continue;
                }

                total++;
                if (shown >= MaxRows)
                {
                    continue;
                }

                shown++;
                list.Add(BuildReportHeader(report));
                for (var f = 0; f < report.Findings.Count && shown < MaxRows; f++, shown++)
                {
                    list.Add(BuildFinding(report.Findings[f]));
                }
            }

            if (total == 0)
            {
                list.Add(MakeLabel(_problemsOnly ? "No problems found." : "No controllers.", "sanim-notice"));
            }
            else if (shown >= MaxRows)
            {
                list.Add(MakeLabel("Showing the first " + MaxRows + " rows. Fix some problems and scan again.", "sanim-notice"));
            }
        }

        private static VisualElement BuildReportHeader(ControllerReport report)
        {
            var item = new VisualElement();
            item.AddToClassList("sanim-item");
            item.AddToClassList("sanim-item--header");
            item.Add(MakeLabel(report.Name, "sanim-item__main"));
            item.Add(MakeLabel(report.Count(FindingSeverity.Error) + " error(s), " + report.Count(FindingSeverity.Warning) + " warning(s)", "sanim-item__side"));
            item.tooltip = report.AssetPath;
            item.RegisterCallback<ClickEvent>(evt =>
            {
                var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(report.AssetPath);
                if (asset != null)
                {
                    Selection.activeObject = asset;
                    EditorGUIUtility.PingObject(asset);
                }
            });
            return item;
        }

        private static VisualElement BuildFinding(ControllerFinding finding)
        {
            var item = new VisualElement();
            item.AddToClassList("sanim-item");
            var main = MakeLabel(finding.Message, "sanim-item__main");
            main.AddToClassList(finding.Severity == FindingSeverity.Error ? "sanim-error" : finding.Severity == FindingSeverity.Warning ? "sanim-warning" : "sanim-info");
            item.Add(main);
            item.Add(MakeLabel(finding.Location, "sanim-item__side"));
            return item;
        }

        // ---- Events ----

        private void BuildEvents()
        {
            _content.Add(MakeLabel("Search the animation events of every clip, and edit them. Events of a clip inside a model file (FBX) are stored in the model's import settings, so saving them reimports the model.", "sanim-notice"));

            var bar = new VisualElement();
            bar.AddToClassList("sanim-row");
            var search = new ToolbarSearchField { value = _search };
            search.AddToClassList("sanim-grow");
            bar.Add(search);
            var status = MakeLabel(_clipStatus, "sanim-notice");
            var list = new VisualElement();
            var editor = new VisualElement();
            bar.Add(new Button(() => StartClipScan(status, list)) { text = "Scan clips" });
            _content.Add(bar);
            _content.Add(status);
            _content.Add(list);
            _content.Add(editor);

            search.RegisterValueChangedCallback(evt =>
            {
                _search = evt.newValue ?? string.Empty;
                FillClips(list, editor);
            });

            FillClips(list, editor);
            FillEventEditor(editor, list);
        }

        private void StartClipScan(Label status, VisualElement list)
        {
            if (_clipLoop != null && _clipLoop.IsRunning)
            {
                return;
            }

            var clips = ClipEventsAccess.FindClips();
            var entries = new List<ClipEntry>(clips.Count);
            status.text = "Scanning...";
            _clipLoop = new BudgetedLoop<AnimationClip>(
                clips,
                clip => entries.Add(new ClipEntry { Clip = clip, Events = ClipEventsAccess.Read(clip) }),
                progress => status.text = "Scanning... " + (progress * 100f).ToString("0", CultureInfo.InvariantCulture) + "%",
                () =>
                {
                    _clips = entries;
                    _clipStatus = entries.Count + " clip(s) found.";
                    status.text = _clipStatus;
                    ShowTab(Tab.Events);
                });
            _clipLoop.Start();
        }

        private void FillClips(VisualElement list, VisualElement editor)
        {
            list.Clear();
            if (_clips == null)
            {
                return;
            }

            var shown = 0;
            var total = 0;
            for (var i = 0; i < _clips.Count; i++)
            {
                var entry = _clips[i];
                if (!EventRules.Matches(_search, entry.Clip.name, entry.Events))
                {
                    continue;
                }

                total++;
                if (shown >= MaxRows)
                {
                    continue;
                }

                shown++;
                var item = new VisualElement();
                item.AddToClassList("sanim-item");
                item.Add(MakeLabel(entry.Clip.name, "sanim-item__main"));
                item.Add(MakeLabel(entry.Events.Count + " event(s)", "sanim-item__side"));
                item.tooltip = AssetDatabase.GetAssetPath(entry.Clip);
                item.RegisterCallback<ClickEvent>(evt =>
                {
                    _editClip = entry.Clip;
                    _editEvents = CloneAll(entry.Events);
                    _eventMessage = string.Empty;
                    FillEventEditor(editor, list);
                });
                list.Add(item);
            }

            if (total == 0)
            {
                list.Add(MakeLabel("No clips match.", "sanim-notice"));
            }
            else if (total > shown)
            {
                list.Add(MakeLabel("Showing " + shown + " of " + total + ". Refine the search to see the rest.", "sanim-notice"));
            }
        }

        private void FillEventEditor(VisualElement editor, VisualElement list)
        {
            editor.Clear();
            if (_editClip == null || _editEvents == null)
            {
                return;
            }

            editor.Add(MakeLabel(_editClip.name + " (" + _editClip.length.ToString("0.###", CultureInfo.InvariantCulture) + " s)", "sanim-section-title"));
            if (ClipEventsAccess.IsImported(_editClip))
            {
                editor.Add(MakeLabel("This clip comes from a model file: saving rewrites the model's import settings and reimports it.", "sanim-notice"));
            }

            var rows = new VisualElement();
            var problems = new VisualElement();
            editor.Add(rows);
            editor.Add(problems);

            Action refresh = () =>
            {
                BuildEventRows(rows, problems);
            };

            var buttons = new VisualElement();
            buttons.AddToClassList("sanim-row");
            buttons.Add(new Button(() =>
            {
                _editEvents.Add(new ClipEventData());
                refresh();
            })
            { text = "Add event" });
            buttons.Add(new Button(() =>
            {
                _editEvents.Add(new ClipEventData { Function = AnimationEventActions.EventFunction, StringParameter = "key" });
                refresh();
            })
            { text = "Add OnAnimationEvent key" });
            buttons.Add(new Button(() =>
            {
                _editEvents = EventRules.Sorted(_editEvents);
                refresh();
            })
            { text = "Sort by time" });
            buttons.Add(new Button(() => SaveEvents(editor, list)) { text = "Save" });
            buttons.Add(new Button(() =>
            {
                _editEvents = CloneAll(ClipEventsAccess.Read(_editClip));
                _eventMessage = string.Empty;
                FillEventEditor(editor, list);
            })
            { text = "Revert" });
            editor.Add(buttons);
            if (_eventMessage.Length > 0)
            {
                editor.Add(MakeLabel(_eventMessage, "sanim-notice"));
            }

            refresh();
        }

        private void BuildEventRows(VisualElement rows, VisualElement problems)
        {
            rows.Clear();
            for (var i = 0; i < _editEvents.Count; i++)
            {
                var item = _editEvents[i];
                var index = i;
                var row = new VisualElement();
                row.AddToClassList("sanim-event");

                var time = new FloatField { value = item.Time, tooltip = "Time in seconds." };
                time.AddToClassList("sanim-event__time");
                time.RegisterValueChangedCallback(evt =>
                {
                    item.Time = evt.newValue;
                    ShowProblems(problems);
                });
                row.Add(time);

                var function = new TextField { value = item.Function, tooltip = "The function to call. Use OnAnimationEvent with Animation Event Actions." };
                function.AddToClassList("sanim-event__function");
                function.RegisterValueChangedCallback(evt =>
                {
                    item.Function = evt.newValue;
                    ShowProblems(problems);
                });
                row.Add(function);

                var text = new TextField { value = item.StringParameter, tooltip = "String parameter: the key for Animation Event Actions." };
                text.AddToClassList("sanim-event__function");
                text.RegisterValueChangedCallback(evt => item.StringParameter = evt.newValue);
                row.Add(text);

                var number = new FloatField { value = item.FloatParameter, tooltip = "Float parameter." };
                number.AddToClassList("sanim-event__small");
                number.RegisterValueChangedCallback(evt => item.FloatParameter = evt.newValue);
                row.Add(number);

                var whole = new IntegerField { value = item.IntParameter, tooltip = "Int parameter." };
                whole.AddToClassList("sanim-event__small");
                whole.RegisterValueChangedCallback(evt => item.IntParameter = evt.newValue);
                row.Add(whole);

                row.Add(new Button(() =>
                {
                    _editEvents.RemoveAt(index);
                    BuildEventRows(rows, problems);
                })
                { text = "Remove" });
                rows.Add(row);
            }

            if (_editEvents.Count == 0)
            {
                rows.Add(MakeLabel("This clip has no events.", "sanim-notice"));
            }

            ShowProblems(problems);
        }

        private void ShowProblems(VisualElement problems)
        {
            problems.Clear();
            foreach (var problem in EventRules.Check(_editEvents, _editClip.length))
            {
                var label = MakeLabel("Event " + (problem.Index + 1) + ": " + problem.Message, "sanim-notice");
                label.AddToClassList(problem.IsError ? "sanim-error" : "sanim-warning");
                problems.Add(label);
            }
        }

        private void SaveEvents(VisualElement editor, VisualElement list)
        {
            foreach (var problem in EventRules.Check(_editEvents, _editClip.length))
            {
                if (problem.IsError)
                {
                    _eventMessage = "Fix the errors before saving: event " + (problem.Index + 1) + ": " + problem.Message;
                    FillEventEditor(editor, list);
                    return;
                }
            }

            var error = ClipEventsAccess.Write(_editClip, EventRules.Sorted(_editEvents));
            if (error != null)
            {
                _eventMessage = error;
            }
            else
            {
                _editEvents = CloneAll(ClipEventsAccess.Read(_editClip));
                for (var i = 0; _clips != null && i < _clips.Count; i++)
                {
                    if (_clips[i].Clip == _editClip)
                    {
                        _clips[i].Events = ClipEventsAccess.Read(_editClip);
                    }
                }

                _eventMessage = "Saved.";
                FillClips(list, editor);
            }

            FillEventEditor(editor, list);
        }

        private static List<ClipEventData> CloneAll(IReadOnlyList<ClipEventData> events)
        {
            var copy = new List<ClipEventData>(events.Count);
            for (var i = 0; i < events.Count; i++)
            {
                copy.Add(events[i].Clone());
            }

            return copy;
        }

        // ---- Import ----

        private void BuildImport()
        {
            _content.Add(MakeLabel("Applies the rig type, loop and root motion of a preset to many model files at once. Preview first: nothing changes until you apply.", "sanim-notice"));

            var presetRow = new VisualElement();
            presetRow.AddToClassList("sanim-row");
            var field = new ObjectField("Preset") { objectType = typeof(AnimationImportPreset), allowSceneObjects = false, value = _preset };
            field.AddToClassList("sanim-grow");
            field.RegisterValueChangedCallback(evt =>
            {
                _preset = evt.newValue as AnimationImportPreset;
                _plan = null;
                ShowTab(Tab.Import);
            });
            presetRow.Add(field);
            presetRow.Add(new Button(CreatePreset) { text = "Create preset" });
            _content.Add(presetRow);

            var scopes = new List<string> { "Selected folders and models", "Whole project" };
            var scope = new DropdownField("Files", scopes, _wholeProject ? 1 : 0);
            scope.RegisterValueChangedCallback(evt =>
            {
                _wholeProject = evt.newValue == scopes[1];
                _plan = null;
                ShowTab(Tab.Import);
            });
            _content.Add(scope);

            var actions = new VisualElement();
            actions.AddToClassList("sanim-row");
            var preview = new Button(PreviewImport) { text = "Preview" };
            preview.SetEnabled(_preset != null);
            actions.Add(preview);
            _content.Add(actions);

            if (_importMessage.Length > 0)
            {
                _content.Add(MakeLabel(_importMessage, "sanim-notice"));
            }

            BuildPlan();
        }

        private void BuildPlan()
        {
            if (_plan == null)
            {
                return;
            }

            var changing = new List<ImportChangeSet>();
            for (var i = 0; i < _plan.Count; i++)
            {
                if (_plan[i].HasChanges)
                {
                    changing.Add(_plan[i]);
                }
            }

            _content.Add(MakeLabel(_plan.Count + " model file(s) checked, " + changing.Count + " would change.", "sanim-notice"));
            var shown = Math.Min(changing.Count, MaxRows);
            for (var i = 0; i < shown; i++)
            {
                var item = new VisualElement();
                item.AddToClassList("sanim-item");
                item.Add(MakeLabel(changing[i].AssetPath, "sanim-item__main"));
                item.Add(MakeLabel(string.Join("; ", changing[i].Changes), "sanim-item__side"));
                _content.Add(item);
            }

            if (changing.Count > shown)
            {
                _content.Add(MakeLabel("Showing " + shown + " of " + changing.Count + ".", "sanim-notice"));
            }

            var apply = new Button(() => ApplyImport(changing)) { text = "Apply to " + changing.Count + " file(s)" };
            apply.SetEnabled(changing.Count > 0);
            var row = new VisualElement();
            row.AddToClassList("sanim-row");
            row.Add(apply);
            _content.Add(row);
        }

        private void PreviewImport()
        {
            var paths = AnimationBatchImporter.FindModels(_wholeProject ? null : SelectedPaths());
            _plan = AnimationBatchImporter.Plan(_preset, paths);
            _importMessage = paths.Count == 0 ? "No model files in the selection. Select folders or FBX files in the Project window, or choose Whole project." : string.Empty;
            ShowTab(Tab.Import);
        }

        private void ApplyImport(List<ImportChangeSet> changing)
        {
            var message = "Change the import settings of " + changing.Count + " model file(s) and reimport them? The files themselves are not modified, but the .meta files are, and this cannot be undone with Edit > Undo.";
            if (!EditorUtility.DisplayDialog("Apply import preset", message, "Apply", "Cancel"))
            {
                return;
            }

            var paths = new List<string>(changing.Count);
            for (var i = 0; i < changing.Count; i++)
            {
                paths.Add(changing[i].AssetPath);
            }

            var changed = AnimationBatchImporter.Apply(_preset, paths);
            _plan = null;
            _importMessage = "Updated " + changed + " model file(s).";
            ShowTab(Tab.Import);
        }

        private void CreatePreset()
        {
            const string folder = "Assets/_Project/Data";
            EnsureFolder("Assets/_Project");
            EnsureFolder(folder);
            var path = AssetDatabase.GenerateUniqueAssetPath(folder + "/AnimationImportPreset.asset");
            var preset = CreateInstance<AnimationImportPreset>();
            AssetDatabase.CreateAsset(preset, path);
            AssetDatabase.SaveAssets();
            _preset = preset;
            Selection.activeObject = preset;
            _importMessage = "Created " + path + ". Select it to set the rig type and the rules.";
            ShowTab(Tab.Import);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        private static List<string> SelectedPaths()
        {
            var paths = new List<string>();
            foreach (var guid in Selection.assetGUIDs)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path))
                {
                    paths.Add(path);
                }
            }

            return paths;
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
