using System;
using System.Collections.Generic;
using System.IO;
using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.SceneLoading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.SceneLoading
{
    /// <summary>
    /// The project's scenes and scene groups in one window: find and open scenes, build and open groups, sync the Build
    /// Settings with what the groups need, check for scenes that are missing and set up the Bootstrap scene.
    /// </summary>
    public sealed class SceneWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.scenes/Editor/SceneWindow.uss";
        private const int MaxRows = 150;

        private enum Tab
        {
            Scenes,
            Groups,
            Build,
            Validator,
            Setup
        }

        private Tab _tab;
        private VisualElement _tabBar;
        private VisualElement _content;

        private string _search = string.Empty;
        private string _newGroupName = "NewGroup";
        private string _message = string.Empty;
        private SceneReport _report;
        private bool _problemsOnly = true;

        [MenuItem(StudioMenuPaths.Project + "Scenes", false, StudioMenuPriority.Project + 1)]
        public static void Open()
        {
            var window = GetWindow<SceneWindow>();
            window.titleContent = new GUIContent("Scenes");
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

            page.Add(MakeLabel("Scenes", "studio-title"));
            page.Add(MakeLabel("Find and open scenes, bundle them into groups that load together, keep the Build Settings in step with them and check that nothing is missing.", "studio-subtitle"));

            _tabBar = new VisualElement();
            _tabBar.AddToClassList("sscn-tabs");
            page.Add(_tabBar);
            _content = new VisualElement();
            page.Add(_content);

            var settings = SceneProject.FindSettings();
            if (settings != null)
            {
                SceneProject.RegisterAllGroups(settings);
            }

            ShowTab(_tab);
        }

        private void ShowTab(Tab tab)
        {
            _tab = tab;
            _tabBar.Clear();
            AddTab(Tab.Scenes, "Scenes");
            AddTab(Tab.Groups, "Groups");
            AddTab(Tab.Build, "Build Settings");
            AddTab(Tab.Validator, "Validator");
            AddTab(Tab.Setup, "Setup");
            _content.Clear();
            switch (tab)
            {
                case Tab.Scenes:
                    BuildScenes();
                    break;
                case Tab.Groups:
                    BuildGroups();
                    break;
                case Tab.Build:
                    BuildBuildTab();
                    break;
                case Tab.Validator:
                    BuildValidator();
                    break;
                default:
                    BuildSetup();
                    break;
            }
        }

        private void AddTab(Tab tab, string title)
        {
            var button = new Button(() => ShowTab(tab)) { text = title };
            button.EnableInClassList("sscn-tab--active", tab == _tab);
            _tabBar.Add(button);
        }

        // ---- Scenes ----

        private void BuildScenes()
        {
            var settings = SceneProject.FindSettings();
            var search = new ToolbarSearchField { value = _search };
            var list = new VisualElement();
            search.RegisterValueChangedCallback(evt =>
            {
                _search = evt.newValue ?? string.Empty;
                FillScenes(list, settings);
            });
            _content.Add(search);
            _content.Add(MakeMessage());
            _content.Add(list);
            FillScenes(list, settings);
        }

        private void FillScenes(VisualElement list, SceneLoaderSettings settings)
        {
            list.Clear();
            var build = SceneProject.ReadBuildSettings();
            var paths = SceneProject.FindAllScenePaths();
            var shown = 0;
            for (var i = 0; i < paths.Count; i++)
            {
                var path = paths[i];
                if (_search.Length > 0 && path.IndexOf(_search, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                if (shown >= MaxRows)
                {
                    list.Add(MakeLabel("Showing the first " + MaxRows + " scenes. Narrow the search to see the rest.", "sscn-notice"));
                    return;
                }

                shown++;
                list.Add(BuildSceneRow(path, build, settings));
            }

            if (shown == 0)
            {
                list.Add(MakeLabel(paths.Count == 0 ? "There are no scenes in the project yet." : "No scene matches the search.", "sscn-notice"));
            }
        }

        private VisualElement BuildSceneRow(string path, List<BuildEntry> build, SceneLoaderSettings settings)
        {
            var item = new VisualElement();
            item.AddToClassList("sscn-item");
            item.Add(MakeLabel(Path.GetFileNameWithoutExtension(path), "sscn-item__main"));
            item.Add(MakeLabel(path, "sscn-item__side"));

            var buildIndex = build.FindIndex(e => e.Path == path);
            if (settings != null && settings.BootstrapScene == path)
            {
                item.Add(MakeLabel("Bootstrap", "sscn-tag"));
            }

            if (buildIndex < 0 || !build[buildIndex].Enabled)
            {
                item.Add(MakeLabel("not in build", "sscn-tag sscn-tag--warn"));
            }
            else
            {
                item.Add(MakeLabel("build " + buildIndex, "sscn-tag"));
            }

            item.Add(new Button(() => OpenScene(path, OpenSceneMode.Single)) { text = "Open" });
            item.Add(new Button(() => OpenScene(path, OpenSceneMode.Additive)) { text = "Add" });
            item.RegisterCallback<ClickEvent>(evt =>
            {
                var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                if (asset != null)
                {
                    EditorGUIUtility.PingObject(asset);
                }
            });
            return item;
        }

        private void OpenScene(string path, OpenSceneMode mode)
        {
            if (mode == OpenSceneMode.Single && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EditorSceneManager.OpenScene(path, mode);
        }

        // ---- Groups ----

        private void BuildGroups()
        {
            _content.Add(MakeLabel("A group is a main scene plus the scenes that go with it. Loading the group loads all of them together and unloads the previous group's scenes. Open scenes in the editor, then create a group from them: the active scene becomes the main scene.", "sscn-notice"));

            var bar = new VisualElement();
            bar.AddToClassList("sscn-row");
            var name = new TextField("Name") { value = _newGroupName };
            name.RegisterValueChangedCallback(evt => _newGroupName = evt.newValue);
            bar.Add(name);
            bar.Add(new Button(CreateGroupFromOpenScenes) { text = "Create group from open scenes" });
            _content.Add(bar);
            _content.Add(MakeMessage());

            var groups = SceneProject.FindAllGroups();
            if (groups.Count == 0)
            {
                _content.Add(MakeLabel("There are no groups yet.", "sscn-notice"));
                return;
            }

            for (var i = 0; i < groups.Count; i++)
            {
                _content.Add(BuildGroupRow(groups[i]));
            }
        }

        private VisualElement BuildGroupRow(SceneGroup group)
        {
            var item = new VisualElement();
            item.AddToClassList("sscn-item");
            item.Add(MakeLabel(group.Id, "sscn-item__main"));
            var main = string.IsNullOrEmpty(group.MainScene) ? "(no main scene)" : Path.GetFileNameWithoutExtension(group.MainScene);
            item.Add(MakeLabel(main + " + " + group.AdditiveScenes.Count + " more", "sscn-item__side"));
            item.Add(new Button(() =>
            {
                if (SceneProject.OpenGroup(group, out var error))
                {
                    _message = "Opened '" + group.Id + "'.";
                }
                else
                {
                    _message = error;
                }

                ShowTab(_tab);
            }) { text = "Open" });
            item.Add(new Button(() =>
            {
                Selection.activeObject = group;
                EditorGUIUtility.PingObject(group);
            }) { text = "Select" });
            return item;
        }

        private void CreateGroupFromOpenScenes()
        {
            var name = _newGroupName.Trim();
            if (name.Length == 0)
            {
                _message = "Give the group a name.";
                ShowTab(_tab);
                return;
            }

            var paths = new List<string>();
            var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(active.path))
            {
                paths.Add(active.path);
            }

            for (var i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (!string.IsNullOrEmpty(scene.path) && !paths.Contains(scene.path))
                {
                    paths.Add(scene.path);
                }
            }

            if (paths.Count == 0)
            {
                _message = "Save the open scene first: a group needs scenes that are files.";
                ShowTab(_tab);
                return;
            }

            var group = SceneProject.CreateGroup(name, paths);
            var settings = SceneProject.EnsureSettings();
            SceneProject.RegisterAllGroups(settings);
            Selection.activeObject = group;
            _message = "Created '" + group.Id + "' with " + paths.Count + " scene(s). Check the Build Settings tab next.";
            ShowTab(_tab);
        }

        // ---- Build Settings ----

        private void BuildBuildTab()
        {
            _content.Add(MakeLabel("Adds the scenes the groups need to the Build Settings, enables the ones that are disabled and puts the Bootstrap scene first. Nothing is removed.", "sscn-notice"));
            _content.Add(MakeMessage());

            var settings = SceneProject.FindSettings();
            if (settings == null)
            {
                _content.Add(MakeLabel("There are no Scene Loader settings yet. Create them in the Setup tab.", "sscn-notice"));
                return;
            }

            var plan = BuildSettingsPlan.Build(
                SceneProject.ReadBuildSettings(),
                SceneProject.RequiredScenes(settings),
                settings.BootstrapScene,
                SceneProject.FindAllScenePaths());

            var lines = new List<string>();
            for (var i = 0; i < plan.Added.Count; i++)
            {
                lines.Add("+ add " + plan.Added[i]);
            }

            for (var i = 0; i < plan.Enabled.Count; i++)
            {
                lines.Add("~ enable " + plan.Enabled[i]);
            }

            if (plan.BootstrapMoved)
            {
                lines.Add("~ move the Bootstrap scene to the first place");
            }

            for (var i = 0; i < plan.MissingFiles.Count; i++)
            {
                lines.Add("! the list has '" + plan.MissingFiles[i] + "' but that scene no longer exists (remove it in the Build Settings)");
            }

            _content.Add(MakeLabel("Preview", "sscn-section-title"));
            _content.Add(MakeLabel(lines.Count == 0 ? "The Build Settings already match the groups." : string.Join("\n", lines), "sscn-plan"));

            var sync = new Button(() =>
            {
                if (!EditorUtility.DisplayDialog("Sync the Build Settings", string.Join("\n", lines) + "\n\nThis changes the project's Build Settings. Continue?", "Sync", "Cancel"))
                {
                    return;
                }

                SceneProject.WriteBuildSettings(plan.Result);
                _message = "Build Settings updated.";
                ShowTab(_tab);
            }) { text = "Sync Build Settings..." };
            sync.SetEnabled(plan.HasChanges);
            _content.Add(sync);
        }

        // ---- Validator ----

        private void BuildValidator()
        {
            _content.Add(MakeLabel("Checks that every scene the groups, the Bootstrap scene and the persistent scenes use exists and is enabled in the Build Settings, that group ids are unique and that the list of the Build Settings has no dead entries.", "sscn-notice"));

            var bar = new VisualElement();
            bar.AddToClassList("sscn-row");
            var list = new VisualElement();
            var status = MakeLabel(_report == null ? string.Empty : _report.Summary(), "sscn-notice");
            bar.Add(new Button(() =>
            {
                _report = SceneValidator.Analyze(SceneProject.Collect(SceneProject.FindSettings()), ScenesEditorSettings.instance.ToRules());
                status.text = _report.Summary();
                FillReport(list);
            }) { text = "Check the project" });
            var problems = new Toggle("Problems only") { value = _problemsOnly };
            problems.RegisterValueChangedCallback(evt =>
            {
                _problemsOnly = evt.newValue;
                FillReport(list);
            });
            bar.Add(problems);
            _content.Add(bar);
            _content.Add(status);
            _content.Add(list);
            FillReport(list);
        }

        private void FillReport(VisualElement list)
        {
            list.Clear();
            if (_report == null)
            {
                return;
            }

            var shown = 0;
            for (var i = 0; i < _report.Findings.Count; i++)
            {
                var finding = _report.Findings[i];
                if (_problemsOnly && finding.Severity == SceneSeverity.Info)
                {
                    continue;
                }

                if (shown >= MaxRows)
                {
                    list.Add(MakeLabel("Showing the first " + MaxRows + " rows.", "sscn-notice"));
                    return;
                }

                shown++;
                list.Add(BuildFinding(finding));
            }

            if (shown == 0)
            {
                list.Add(MakeLabel("No problems found.", "sscn-notice"));
            }
        }

        private static VisualElement BuildFinding(SceneFinding finding)
        {
            var item = new VisualElement();
            item.AddToClassList("sscn-item");
            var main = MakeLabel(finding.Message, "sscn-item__main");
            main.AddToClassList(finding.Severity == SceneSeverity.Error ? "sscn-error" : finding.Severity == SceneSeverity.Warning ? "sscn-warning" : "sscn-info");
            item.Add(main);
            var location = finding.Location;
            item.RegisterCallback<ClickEvent>(evt => Ping(location));
            return item;
        }

        private static void Ping(string location)
        {
            UnityEngine.Object target = AssetDatabase.LoadAssetAtPath<SceneAsset>(location);
            if (target == null)
            {
                var groups = SceneProject.FindAllGroups();
                for (var i = 0; i < groups.Count && target == null; i++)
                {
                    if (groups[i].name == location)
                    {
                        target = groups[i];
                    }
                }
            }

            if (target != null)
            {
                Selection.activeObject = target;
                EditorGUIUtility.PingObject(target);
            }
        }

        // ---- Setup ----

        private void BuildSetup()
        {
            var settings = SceneProject.FindSettings();
            if (settings == null)
            {
                _content.Add(MakeLabel("The Scene Loader keeps its configuration in one asset under a Resources folder, so it is part of every build. It does not exist yet.", "sscn-notice"));
                _content.Add(new Button(() =>
                {
                    var created = SceneProject.EnsureSettings();
                    SceneProject.RegisterAllGroups(created);
                    _message = "Created " + AssetDatabase.GetAssetPath(created) + ".";
                    ShowTab(_tab);
                }) { text = "Create Scene Loader settings" });
                _content.Add(MakeMessage());
                return;
            }

            _content.Add(MakeMessage());
            var serialized = new SerializedObject(settings);

            var bootstrapProperty = serialized.FindProperty("_bootstrapScene");
            var bootstrap = new ObjectField("Bootstrap scene") { objectType = typeof(SceneAsset), allowSceneObjects = false };
            bootstrap.SetValueWithoutNotify(AssetDatabase.LoadAssetAtPath<SceneAsset>(bootstrapProperty.stringValue));
            bootstrap.RegisterValueChangedCallback(evt =>
            {
                serialized.Update();
                serialized.FindProperty("_bootstrapScene").stringValue = ScenePathList.PathOf(evt.newValue);
                serialized.ApplyModifiedProperties();
                BootstrapPlayMode.Apply();
            });
            _content.Add(bootstrap);
            _content.Add(new Button(CreateBootstrapScene) { text = "Create a Bootstrap scene" });

            _content.Add(MakeLabel("Persistent scenes", "sscn-section-title"));
            _content.Add(MakeLabel("These are never unloaded when a group changes, besides the Bootstrap scene.", "sscn-notice"));
            _content.Add(ScenePathList.Create(serialized, "_persistentScenes", "Add scene"));

            _content.Add(MakeLabel("Loading", "sscn-section-title"));
            _content.Add(new PropertyField(serialized.FindProperty("_startGroup"), "Start group"));
            _content.Add(new PropertyField(serialized.FindProperty("_fadeSeconds"), "Fade seconds"));
            _content.Add(new PropertyField(serialized.FindProperty("_minimumLoadSeconds"), "Minimum load seconds"));
            _content.Bind(serialized);

            var play = new Toggle("Play always starts the Bootstrap scene") { value = ScenesEditorSettings.instance.PlayFromBootstrap };
            play.RegisterValueChangedCallback(evt =>
            {
                ScenesEditorSettings.instance.SetPlayFromBootstrap(evt.newValue);
                BootstrapPlayMode.Apply();
            });
            _content.Add(play);
            _content.Add(MakeLabel("With this on, the Play button starts the Bootstrap scene, which then loads the scene you were editing. Turn it off to play the open scene directly.", "sscn-notice"));

            _content.Add(new Button(() =>
            {
                Selection.activeObject = settings;
                EditorGUIUtility.PingObject(settings);
            }) { text = "Select the settings asset" });
        }

        private void CreateBootstrapScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var settings = SceneProject.EnsureSettings();
            var folder = SceneProject.Root + "/Scenes";
            SceneProject.EnsureFolder(folder);
            var path = AssetDatabase.GenerateUniqueAssetPath(folder + "/Bootstrap.unity");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var host = new GameObject("Scene Bootstrap");
            host.AddComponent<SceneBootstrap>();
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                _message = "Could not save the scene at " + path + ".";
                ShowTab(_tab);
                return;
            }

            var serialized = new SerializedObject(settings);
            serialized.FindProperty("_bootstrapScene").stringValue = path;
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            BootstrapPlayMode.Apply();
            _message = "Created " + path + " and set it as the Bootstrap scene. Sync the Build Settings next.";
            ShowTab(_tab);
        }

        // ---- Helpers ----

        private Label MakeMessage()
        {
            return MakeLabel(_message, "sscn-message");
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
