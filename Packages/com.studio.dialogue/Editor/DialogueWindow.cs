using System;
using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.Dialogue;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Dialogue
{
    /// <summary>Lists the dialogues and quests of the project, finds their problems, and puts the objects a game needs into the scene.</summary>
    public sealed class DialogueWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.dialogue/Editor/DialogueWindow.uss";

        private enum Tab
        {
            Dialogues = 0,
            Quests = 1,
            Problems = 2,
            Setup = 3
        }

        private Tab _tab = Tab.Dialogues;
        private string _search = string.Empty;
        private string _notice = string.Empty;
        private bool _saveQuests = true;

        private Label _noticeLabel;
        private VisualElement _tabBar;
        private VisualElement _content;
        private bool _refreshQueued;
        private VisualElement _list;
        private Action _fill;

        [MenuItem(StudioMenuPaths.Gameplay + "Dialogue and Quests", false, StudioMenuPriority.Gameplay + 3)]
        public static void Open()
        {
            var window = GetWindow<DialogueWindow>();
            window.titleContent = new GUIContent("Dialogue and Quests");
            window.minSize = new Vector2(380f, 460f);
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

            page.Add(MakeLabel("Dialogue and Quests", "studio-title"));
            page.Add(MakeLabel("Conversations with branches and a quest log, the same way in every game.", "studio-subtitle"));

            _noticeLabel = new Label();
            _noticeLabel.AddToClassList("sdq-notice");
            page.Add(_noticeLabel);

            _tabBar = new VisualElement();
            _tabBar.AddToClassList("sdq-row");
            page.Add(_tabBar);

            _content = new VisualElement();
            page.Add(_content);

            Rebuild();
        }

        private void OnProjectChange()
        {
            QueueRefresh();
        }

        private void QueueRefresh()
        {
            if (_refreshQueued || rootVisualElement == null)
            {
                return;
            }

            _refreshQueued = true;
            rootVisualElement.schedule.Execute(() =>
            {
                _refreshQueued = false;
                Rebuild();
            }).ExecuteLater(300);
        }

        private void Rebuild()
        {
            if (_content == null)
            {
                return;
            }

            _noticeLabel.text = _notice;
            _noticeLabel.style.display = _notice.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;

            _tabBar.Clear();
            AddTab("Dialogues", Tab.Dialogues);
            AddTab("Quests", Tab.Quests);
            AddTab("Problems", Tab.Problems);
            AddTab("Setup", Tab.Setup);

            _content.Clear();
            _list = null;
            _fill = null;
            switch (_tab)
            {
                case Tab.Dialogues:
                    BuildDialogues();
                    break;
                case Tab.Quests:
                    BuildQuests();
                    break;
                case Tab.Problems:
                    BuildProblems();
                    break;
                default:
                    BuildSetup();
                    break;
            }
        }

        private void AddTab(string title, Tab tab)
        {
            var button = new Button(() =>
            {
                _tab = tab;
                Rebuild();
            })
            {
                text = title
            };
            button.AddToClassList("sdq-tab");
            button.EnableInClassList("sdq-tab--active", _tab == tab);
            _tabBar.Add(button);
        }

        // ---------- Dialogues ----------

        private void BuildDialogues()
        {
            var graphs = DialogueProject.FindGraphs();
            var report = DialogueValidator.Analyze(graphs, DialogueProject.FindQuests(), DialogueProject.KnownItemIds());

            var bar = new VisualElement();
            bar.AddToClassList("sdq-row");
            bar.Add(MakeSearch());
            bar.Add(new Button(() =>
            {
                var graph = DialogueProject.CreateGraph("New Dialogue");
                Select(graph);
                _notice = "Created '" + graph.Title + "'. Edit it in the Inspector.";
                Rebuild();
            })
            {
                text = "New dialogue"
            });
            _content.Add(bar);

            _list = new VisualElement();
            _content.Add(_list);
            _fill = () =>
            {
                _list.Clear();
                var shown = 0;
                for (var i = 0; i < graphs.Count; i++)
                {
                    var graph = graphs[i];
                    if (!Matches(graph.Title, graph.Id))
                    {
                        continue;
                    }

                    shown++;
                    _list.Add(BuildRow(graph, graph.Title, graph.Id, graph.Nodes.Count + " node" + (graph.Nodes.Count == 1 ? string.Empty : "s"), report.Count(graph), true));
                }

                AddEmptyOrSummary(graphs.Count, shown, "No dialogues yet", "Create one with \"New dialogue\".", "dialogue");
            };
            _fill();
        }

        // ---------- Quests ----------

        private void BuildQuests()
        {
            var quests = DialogueProject.FindQuests();
            var report = DialogueValidator.Analyze(DialogueProject.FindGraphs(), quests, DialogueProject.KnownItemIds());

            var bar = new VisualElement();
            bar.AddToClassList("sdq-row");
            bar.Add(MakeSearch());
            bar.Add(new Button(() =>
            {
                var quest = DialogueProject.CreateQuest("New Quest");
                Select(quest);
                _notice = "Created '" + quest.Title + "'. Edit it in the Inspector.";
                Rebuild();
            })
            {
                text = "New quest"
            });
            _content.Add(bar);

            _list = new VisualElement();
            _content.Add(_list);
            _fill = () =>
            {
                _list.Clear();
                var shown = 0;
                for (var i = 0; i < quests.Count; i++)
                {
                    var quest = quests[i];
                    if (!Matches(quest.Title, quest.Id))
                    {
                        continue;
                    }

                    shown++;
                    var count = quest.Objectives.Count;
                    _list.Add(BuildRow(quest, quest.Title, quest.Id, count + " objective" + (count == 1 ? string.Empty : "s"), report.Count(quest), false));
                }

                AddEmptyOrSummary(quests.Count, shown, "No quests yet", "Create one with \"New quest\".", "quest");
            };
            _fill();
        }

        private VisualElement BuildRow(UnityEngine.Object asset, string title, string id, string detail, int problems, bool canPlay)
        {
            var row = new VisualElement();
            row.AddToClassList("sdq-item");
            row.RegisterCallback<ClickEvent>(_ => Select(asset));

            var name = new Label(title);
            name.AddToClassList("sdq-item__name");
            row.Add(name);

            var idLabel = new Label(string.IsNullOrEmpty(id) ? "(no id)" : id);
            idLabel.AddToClassList("sdq-item__meta");
            row.Add(idLabel);

            var detailLabel = new Label(detail);
            detailLabel.AddToClassList("sdq-item__meta");
            row.Add(detailLabel);

            if (canPlay && Application.isPlaying)
            {
                var graph = asset as DialogueGraph;
                var play = new Button(() =>
                {
                    var runner = DialogueRunner.Main;
                    _notice = runner == null
                        ? "There is no Dialogue Runner in the scene."
                        : runner.Play(graph) ? "Playing '" + graph.Title + "'." : "A dialogue is already running.";
                    Rebuild();
                })
                {
                    text = "Play"
                };
                play.RegisterCallback<ClickEvent>(evt => evt.StopPropagation());
                row.Add(play);
            }

            if (problems > 0)
            {
                var badge = new Label(problems.ToString());
                badge.AddToClassList("sdq-badge");
                row.Add(badge);
            }

            return row;
        }

        private void AddEmptyOrSummary(int total, int shown, string emptyTitle, string emptyHint, string noun)
        {
            if (total == 0)
            {
                _list.Add(new StudioEmptyState(emptyTitle, emptyHint));
                return;
            }

            if (shown == 0)
            {
                _list.Add(new StudioEmptyState("Nothing to show", "No " + noun + " matches the search."));
                return;
            }

            var summary = new Label(total + " " + noun + (total == 1 ? string.Empty : "s") + ".");
            summary.AddToClassList("sdq-notice");
            _list.Add(summary);
        }

        // ---------- Problems ----------

        private void BuildProblems()
        {
            var report = DialogueProject.Validate();

            var bar = new VisualElement();
            bar.AddToClassList("sdq-row");
            bar.Add(new Button(Rebuild) { text = "Check again" });
            _content.Add(bar);

            var summary = new Label(report.Summary());
            summary.AddToClassList("sdq-notice");
            _content.Add(summary);

            if (report.DialogueCount == 0 && report.QuestCount == 0)
            {
                _content.Add(new StudioEmptyState("Nothing to check", "Create a dialogue or a quest first."));
                return;
            }

            if (report.Findings.Count == 0)
            {
                _content.Add(new StudioEmptyState("No problems", "Every dialogue and quest passed the checks."));
                return;
            }

            for (var i = 0; i < report.Findings.Count; i++)
            {
                var finding = report.Findings[i];
                var row = new VisualElement();
                row.AddToClassList("sdq-finding");
                row.AddToClassList("sdq-finding--" + finding.Severity.ToString().ToLowerInvariant());
                row.RegisterCallback<ClickEvent>(_ => Select(finding.Subject));

                var title = new Label(finding.Location.Length > 0 ? finding.SubjectName + " > " + finding.Location : finding.SubjectName);
                title.AddToClassList("sdq-finding__title");
                row.Add(title);

                var message = new Label(finding.Message);
                message.AddToClassList("sdq-finding__message");
                row.Add(message);
                _content.Add(row);
            }
        }

        // ---------- Setup ----------

        private void BuildSetup()
        {
            var database = DialogueProject.FindDatabase();
            _content.Add(MakeLabel("1. The database", "sdq-section__title"));
            var databaseText = database == null
                ? "The project has no database, so dialogues and quests cannot be found by id at run time (the console, triggers by id and the quest log need it)."
                : "Database: " + AssetDatabase.GetAssetPath(database) + " (" + database.Dialogues.Count + " dialogues, " + database.Quests.Count + " quests).";
            _content.Add(MakeNotice(databaseText));

            var databaseBar = new VisualElement();
            databaseBar.AddToClassList("sdq-row");
            databaseBar.Add(new Button(() =>
            {
                var created = database == null;
                var target = DialogueProject.EnsureDatabase();
                var added = created ? 0 : DialogueProject.AddAll(target);
                AssetDatabase.SaveAssets();
                _notice = created ? "Created the database with everything in the project." : "Added " + added + " asset(s) to the database.";
                Rebuild();
            })
            {
                text = database == null ? "Create the database" : "Add everything missing"
            });
            _content.Add(databaseBar);

            _content.Add(MakeLabel("2. In the open scene", "sdq-section__title"));
            _content.Add(MakeNotice("A Quest Manager keeps the quest log. A Dialogue Runner plays conversations and its view shows them. The tracker lists the quests in progress."));

            if (DialogueSetup.CanSaveQuests)
            {
                var saveToggle = new Toggle("Save the quests with the Save System") { value = _saveQuests };
                saveToggle.RegisterValueChangedCallback(evt => _saveQuests = evt.newValue);
                _content.Add(saveToggle);
            }

            var sceneBar = new VisualElement();
            sceneBar.AddToClassList("sdq-row");
            sceneBar.Add(new Button(() => Run(DialogueSetup.AddQuestManager(_saveQuests))) { text = "Add Quest Manager" });
            sceneBar.Add(new Button(() => Run(DialogueSetup.AddDialogueRunner())) { text = "Add Dialogue Runner and view" });
            sceneBar.Add(new Button(() => Run(DialogueSetup.AddQuestTracker())) { text = "Add Quest Tracker" });
            _content.Add(sceneBar);

            if (OptionalTypes.Find(OptionalTypes.DialogueInteractable) != null)
            {
                _content.Add(MakeNotice("The Interaction System is installed: add a Dialogue Interactable to a character to start a conversation when the player uses it."));
            }
        }

        private void Run(string message)
        {
            _notice = message;
            Rebuild();
        }

        // ---------- Helpers ----------

        private VisualElement MakeSearch()
        {
            var search = new ToolbarSearchField { value = _search };
            search.AddToClassList("sdq-grow");
            search.RegisterValueChangedCallback(evt =>
            {
                _search = evt.newValue ?? string.Empty;
                if (_fill != null)
                {
                    _fill();
                }
            });
            return search;
        }

        private bool Matches(string title, string id)
        {
            var needle = _search.Trim();
            return needle.Length == 0
                   || (title != null && title.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
                   || (id != null && id.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static void Select(UnityEngine.Object asset)
        {
            if (asset == null)
            {
                return;
            }

            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        private static Label MakeLabel(string text, string className)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            return label;
        }

        private static Label MakeNotice(string text)
        {
            var label = new Label(text);
            label.AddToClassList("sdq-notice");
            return label;
        }
    }
}
