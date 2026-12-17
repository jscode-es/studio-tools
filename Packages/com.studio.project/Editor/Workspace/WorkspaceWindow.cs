using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Workspace
{
    /// <summary>
    /// A quick way to move around the project: every scene one click away (with the recent ones first), the favorite assets of
    /// the person using it, and the rules that color the Hierarchy.
    /// </summary>
    public sealed class WorkspaceWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.project/Editor/Workspace/Workspace.uss";

        private enum Tab
        {
            Scenes,
            Favorites,
            Rules,
        }

        private Tab _tab = Tab.Scenes;
        private string _filter = string.Empty;
        private VisualElement _page;
        private VisualElement _body;

        [MenuItem(StudioMenuPaths.Project + "Workspace", false, StudioMenuPriority.Project + 1)]
        public static void Open()
        {
            var window = GetWindow<WorkspaceWindow>();
            window.titleContent = new GUIContent("Workspace");
            window.minSize = new Vector2(360f, 320f);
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
            Rebuild();
        }

        private void OnFocus()
        {
            if (_page != null && _tab != Tab.Rules)
            {
                RebuildBody();
            }
        }

        private void Rebuild()
        {
            _page.Clear();
            _page.Add(MakeLabel("Workspace", "studio-title"));
            _page.Add(MakeLabel("Open any scene in one click, keep your favorite assets at hand and set how the Hierarchy is colored.", "studio-subtitle"));

            var tabs = new VisualElement();
            tabs.AddToClassList("ws-tabs");
            AddTab(tabs, Tab.Scenes, "Scenes");
            AddTab(tabs, Tab.Favorites, "Favorites");
            AddTab(tabs, Tab.Rules, "Hierarchy rules");
            _page.Add(tabs);

            _body = new VisualElement();
            _page.Add(_body);
            RebuildBody();
        }

        private void AddTab(VisualElement tabs, Tab tab, string text)
        {
            var button = new Button(() =>
            {
                _tab = tab;
                Rebuild();
            })
            {
                text = text,
            };
            button.AddToClassList("ws-tab");
            if (_tab == tab)
            {
                button.AddToClassList("ws-tab--active");
            }

            tabs.Add(button);
        }

        private void RebuildBody()
        {
            _body.Clear();
            switch (_tab)
            {
                case Tab.Scenes:
                    BuildScenes();
                    break;
                case Tab.Favorites:
                    BuildFavorites();
                    break;
                default:
                    _body.Add(WorkspaceSettingsPanel.Create());
                    break;
            }
        }

        private void BuildScenes()
        {
            var search = new ToolbarSearchField { value = _filter };
            search.RegisterValueChangedCallback(evt =>
            {
                _filter = evt.newValue ?? string.Empty;
                RebuildBody();
            });
            _body.Add(search);

            var all = WorkspaceScenes.AllScenePaths();
            if (all.Count == 0)
            {
                _body.Add(new HelpBox("There are no scenes in the Assets folder yet.", HelpBoxMessageType.Info));
                return;
            }

            var builds = WorkspaceScenes.BuildIndexes();
            var openPaths = new HashSet<string>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                openPaths.Add(SceneManager.GetSceneAt(i).path);
            }

            var filtered = WorkspaceSceneFilter.Filter(all, _filter);
            if (string.IsNullOrWhiteSpace(_filter))
            {
                var recent = new List<string>();
                foreach (var guid in WorkspaceUserData.instance.RecentSceneGuids)
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!string.IsNullOrEmpty(path) && all.Contains(path))
                    {
                        recent.Add(path);
                    }
                }

                if (recent.Count > 0)
                {
                    _body.Add(MakeLabel("Recent", "ws-section"));
                    foreach (var path in recent)
                    {
                        AddSceneRow(path, builds, openPaths);
                    }
                }

                _body.Add(MakeLabel("All scenes (" + filtered.Count + ")", "ws-section"));
            }

            foreach (var path in filtered)
            {
                AddSceneRow(path, builds, openPaths);
            }

            if (filtered.Count == 0)
            {
                _body.Add(MakeLabel("No scene matches the filter.", "ws-note"));
            }
        }

        private void AddSceneRow(string path, Dictionary<string, int> builds, HashSet<string> openPaths)
        {
            var row = new VisualElement();
            row.AddToClassList("ws-row");
            if (openPaths.Contains(path))
            {
                row.AddToClassList("ws-row--current");
            }

            row.tooltip = path;
            row.Add(MakeLabel(WorkspaceSceneFilter.NameOf(path), "ws-row__name"));
            row.Add(MakeLabel(builds.TryGetValue(path, out var index) ? "Build " + index : "not in build", "ws-row__meta"));
            row.Add(new Button(() => WorkspaceScenes.Open(path, false)) { text = "Open" });
            row.Add(new Button(() => WorkspaceScenes.Open(path, true)) { text = "Add" });
            row.Add(new Button(() => WorkspaceScenes.Ping(path)) { text = "Ping" });
            _body.Add(row);
        }

        private void BuildFavorites()
        {
            var drop = MakeLabel("Drop assets here, or select them and press Add selection.", "ws-drop");
            drop.RegisterCallback<DragUpdatedEvent>(_ =>
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Link;
                drop.AddToClassList("ws-drop--over");
            });
            drop.RegisterCallback<DragLeaveEvent>(_ => drop.RemoveFromClassList("ws-drop--over"));
            drop.RegisterCallback<DragPerformEvent>(_ =>
            {
                DragAndDrop.AcceptDrag();
                var data = WorkspaceUserData.instance;
                foreach (var reference in DragAndDrop.objectReferences)
                {
                    var path = AssetDatabase.GetAssetPath(reference);
                    var guid = string.IsNullOrEmpty(path) ? string.Empty : AssetDatabase.AssetPathToGUID(path);
                    if (!string.IsNullOrEmpty(guid) && !data.FavoriteGuids.Contains(guid))
                    {
                        data.FavoriteGuids.Add(guid);
                    }
                }

                data.SaveSettings();
                RebuildBody();
            });
            _body.Add(drop);

            var bar = new VisualElement();
            bar.AddToClassList("ws-bar");
            bar.Add(new Button(() =>
            {
                var data = WorkspaceUserData.instance;
                foreach (var guid in Selection.assetGUIDs)
                {
                    if (!data.FavoriteGuids.Contains(guid))
                    {
                        data.FavoriteGuids.Add(guid);
                    }
                }

                data.SaveSettings();
                RebuildBody();
            })
            {
                text = "Add selection",
            });
            _body.Add(bar);

            var favorites = WorkspaceUserData.instance.FavoriteGuids;
            if (favorites.Count == 0)
            {
                _body.Add(new HelpBox("No favorites yet. Right-click an asset and choose Studio > Toggle Favorite, or drop assets above. Favorites are personal and are not shared through Git.", HelpBoxMessageType.Info));
                return;
            }

            var guids = new List<string>(favorites);
            foreach (var guid in guids)
            {
                AddFavoriteRow(guid);
            }
        }

        private void AddFavoriteRow(string guid)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var missing = string.IsNullOrEmpty(path);

            var row = new VisualElement();
            row.AddToClassList("ws-row");
            row.tooltip = missing ? guid : path;

            var name = MakeLabel(missing ? "(missing asset)" : WorkspaceSceneFilter.NameOf(path), "ws-row__name");
            if (missing)
            {
                name.AddToClassList("ws-row__missing");
            }

            row.Add(name);
            row.Add(MakeLabel(missing ? string.Empty : WorkspaceSceneFilter.FolderOf(path), "ws-row__meta"));

            if (!missing)
            {
                row.Add(new Button(() => WorkspaceScenes.OpenAsset(path)) { text = "Open" });
                row.Add(new Button(() => WorkspaceScenes.Ping(path)) { text = "Ping" });
            }

            row.Add(new Button(() => MoveFavorite(guid, -1)) { text = "Up" });
            row.Add(new Button(() => MoveFavorite(guid, 1)) { text = "Down" });
            row.Add(new Button(() =>
            {
                var data = WorkspaceUserData.instance;
                data.FavoriteGuids.Remove(guid);
                data.SaveSettings();
                RebuildBody();
            })
            {
                text = "Remove",
            });
            _body.Add(row);
        }

        private void MoveFavorite(string guid, int offset)
        {
            var data = WorkspaceUserData.instance;
            if (WorkspaceLists.Move(data.FavoriteGuids, guid, offset))
            {
                data.SaveSettings();
                RebuildBody();
            }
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
