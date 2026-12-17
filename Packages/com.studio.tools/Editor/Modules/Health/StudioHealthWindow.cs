using System;
using System.Globalization;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Health
{
    /// <summary>
    /// Every pre-build check of every module in one place. Run them all (one per editor tick, with a cancel button) or one
    /// at a time, open the module that owns a check, and apply the repair of the checks that offer one.
    /// </summary>
    public sealed class StudioHealthWindow : EditorWindow
    {
        private const string StylePath = StudioPaths.PackageRoot + "/Editor/Modules/Health/StudioHealth.uss";

        private static StudioHealthRunner s_runner;

        private VisualElement _list;
        private Label _summary;
        private ProgressBar _progress;
        private Button _runAll;
        private Button _cancel;
        private string _filter = string.Empty;
        private bool _problemsOnly;
        private string _message = string.Empty;
        private Label _messageLabel;

        [MenuItem(StudioBuiltInSearchSource.HealthMenuPath, false, StudioMenuPriority.QADebug)]
        public static void Open()
        {
            var window = GetWindow<StudioHealthWindow>();
            window.titleContent = new GUIContent("Studio Health");
            window.minSize = new Vector2(380f, 320f);
            window.Show();
        }

        private static StudioHealthRunner Runner => s_runner ??= new StudioHealthRunner(StudioPreflightChecks.Discover());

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

            page.Add(MakeLabel("Health", "studio-title"));
            page.Add(MakeLabel("The pre-build checks of every Studio module. A failed check blocks a build made with the Build Manager; warnings do not.", "studio-subtitle"));

            var bar = new VisualElement();
            bar.AddToClassList("shl-bar");
            _runAll = new Button(() => Runner.StartAll()) { text = "Run all checks" };
            _cancel = new Button(() => Runner.Cancel()) { text = "Cancel" };
            var search = new ToolbarSearchField { value = _filter };
            search.AddToClassList("studio-grow");
            search.RegisterValueChangedCallback(evt =>
            {
                _filter = evt.newValue ?? string.Empty;
                Rebuild();
            });
            var problems = new Toggle("Problems only") { value = _problemsOnly };
            problems.RegisterValueChangedCallback(evt =>
            {
                _problemsOnly = evt.newValue;
                Rebuild();
            });
            bar.Add(_runAll);
            bar.Add(_cancel);
            bar.Add(search);
            bar.Add(problems);
            page.Add(bar);

            _progress = new ProgressBar { title = "Running checks" };
            page.Add(_progress);
            _summary = MakeLabel(string.Empty, "shl-summary");
            page.Add(_summary);
            _messageLabel = MakeLabel(_message, "shl-message");
            page.Add(_messageLabel);
            _list = new VisualElement();
            page.Add(_list);

            Runner.Changed += OnChanged;
            EditorApplication.update += Tick;
            Rebuild();
        }

        private void OnDisable()
        {
            EditorApplication.update -= Tick;
            if (s_runner != null)
            {
                s_runner.Changed -= OnChanged;
            }
        }

        private void Tick()
        {
            if (Runner.IsRunning)
            {
                Runner.Step();
            }
        }

        private void OnChanged()
        {
            Rebuild();
        }

        private void Rebuild()
        {
            if (_list == null)
            {
                return;
            }

            var runner = Runner;
            var running = runner.IsRunning;
            _runAll.SetEnabled(!running);
            _cancel.SetEnabled(running);
            _progress.style.display = running ? DisplayStyle.Flex : DisplayStyle.None;
            _progress.value = runner.Progress * 100f;

            var summary = runner.Summarize();
            _summary.text = summary.ToString();
            _summary.EnableInClassList("shl-summary--ok", summary.IsHealthy && summary.Warnings == 0 && summary.NotRun == 0);
            _summary.EnableInClassList("shl-summary--warn", summary.IsHealthy && (summary.Warnings > 0 || summary.NotRun > 0));
            _summary.EnableInClassList("shl-summary--bad", !summary.IsHealthy);
            _messageLabel.text = _message;

            _list.Clear();
            if (runner.Entries.Count == 0)
            {
                _list.Add(new StudioEmptyState("No checks installed", "Modules that can check a build before it is made (Asset Validator, Scenes, Rendering...) add their checks here."));
                return;
            }

            var shown = 0;
            for (var i = 0; i < runner.Entries.Count; i++)
            {
                var entry = runner.Entries[i];
                if (_problemsOnly && !entry.HasProblems)
                {
                    continue;
                }

                if (_filter.Length > 0
                    && entry.Check.Title.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) < 0
                    && entry.Message.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                shown++;
                _list.Add(BuildRow(entry));
            }

            if (shown == 0)
            {
                _list.Add(new StudioEmptyState("Nothing to show", _problemsOnly ? "No check has problems. Turn off 'Problems only' to see them all." : "No check matches the filter."));
            }
        }

        private VisualElement BuildRow(StudioHealthEntry entry)
        {
            var row = new VisualElement();
            row.AddToClassList("shl-row");

            var chip = MakeLabel(ChipText(entry.Status), "shl-chip");
            chip.AddToClassList("shl-chip--" + entry.Status.ToString().ToLowerInvariant());
            row.Add(chip);
            row.Add(MakeLabel(entry.Check.Title, "shl-row__title"));
            row.Add(MakeLabel(entry.Status == StudioHealthStatus.NotRun ? "Not run yet." : entry.Message, "shl-row__summary"));
            if (entry.Status != StudioHealthStatus.NotRun && entry.Status != StudioHealthStatus.Running)
            {
                row.Add(MakeLabel(entry.Milliseconds.ToString("F0", CultureInfo.InvariantCulture) + " ms", "shl-row__time"));
            }

            var id = entry.Check.Id;
            var run = new Button(() => Runner.Start(id)) { text = "Run" };
            run.SetEnabled(entry.Status != StudioHealthStatus.Running);
            row.Add(run);

            var module = StudioHealthLinks.FindModule(entry.Check, StudioModuleRegistry.Default.Modules);
            if (module != null)
            {
                row.Add(new Button(module.Open) { text = "Open" });
            }

            if (entry.CanFix)
            {
                var fix = (IStudioPreflightFix)entry.Check;
                row.Add(new Button(() =>
                {
                    _message = Runner.Fix(id);
                    Rebuild();
                }) { text = fix.FixLabel });
            }

            return row;
        }

        private static string ChipText(StudioHealthStatus status)
        {
            switch (status)
            {
                case StudioHealthStatus.Passed:
                    return "OK";
                case StudioHealthStatus.Warnings:
                    return "WARN";
                case StudioHealthStatus.Failed:
                    return "FAIL";
                case StudioHealthStatus.Crashed:
                    return "CRASH";
                case StudioHealthStatus.Running:
                    return "...";
                default:
                    return "-";
            }
        }

        private static Label MakeLabel(string text, string classes)
        {
            var label = new Label(text);
            foreach (var name in classes.Split(' '))
            {
                if (name.Length > 0)
                {
                    label.AddToClassList(name);
                }
            }

            return label;
        }
    }
}
