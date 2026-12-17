using System;
using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.AI.BehaviourTree;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.BehaviourTree
{
    /// <summary>
    /// The visual editor of behaviour trees: a canvas with the nodes, a side panel with the selected node's settings, the
    /// blackboard and the problems of the tree. In Play Mode it shows what a running NPC is doing.
    /// </summary>
    public sealed class BehaviourTreeWindow : EditorWindow
    {
        private const string UxmlPath = "Packages/com.studio.behaviourtree/Editor/BehaviourTree.uxml";
        private const int RecentFrames = 90;
        private const long DebugRefreshMilliseconds = 150;

        [SerializeField]
        private BehaviourTreeAsset _asset;

        private SerializedObject _serialized;
        private BtCanvas _canvas;
        private ObjectField _treeField;
        private VisualElement _noticeArea;
        private VisualElement _editorArea;
        private VisualElement _emptyArea;
        private VisualElement _nodeInspector;
        private VisualElement _blackboardArea;
        private VisualElement _issuesArea;
        private Label _debugTitle;
        private Label _debugValues;
        private Button _addButton;
        private List<BtIssue> _issues = new List<BtIssue>();
        private bool _built;
        private bool _debugShown;

        [MenuItem(StudioMenuPaths.AI + "Behaviour Tree", false, StudioMenuPriority.AI)]
        public static void Open()
        {
            var window = GetWindow<BehaviourTreeWindow>();
            window.titleContent = new GUIContent("Behaviour Tree");
            window.minSize = new Vector2(760f, 420f);
            window.Show();
        }

        public static void Open(BehaviourTreeAsset asset)
        {
            Open();
            GetWindow<BehaviourTreeWindow>().SetAsset(asset);
        }

        private void OnEnable()
        {
            Undo.undoRedoPerformed += OnUndoRedo;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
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

            _noticeArea = root.Q("notice-area");
            _editorArea = root.Q("editor-area");
            _emptyArea = root.Q("empty-area");
            _nodeInspector = root.Q("node-inspector");
            _blackboardArea = root.Q("blackboard-area");
            _issuesArea = root.Q("issues-area");
            _debugTitle = root.Q<Label>("debug-title");
            _debugValues = root.Q<Label>("debug-values");
            _addButton = root.Q<Button>("add-button");
            _treeField = root.Q<ObjectField>("tree-field");
            _treeField.objectType = typeof(BehaviourTreeAsset);
            _treeField.RegisterValueChangedCallback(evt => SetAsset(evt.newValue as BehaviourTreeAsset));

            _canvas = new BtCanvas();
            root.Q("canvas-host").Add(_canvas);
            _canvas.SelectionChanged += RebuildInspector;
            _canvas.NodeDragStarted += OnNodeDragStarted;
            _canvas.NodeDragEnded += OnNodeDragEnded;
            _canvas.ConnectionRequested += OnConnectionRequested;
            _canvas.DeleteRequested += OnDeleteRequested;
            _canvas.DisconnectRequested += OnDisconnectRequested;
            _canvas.AddNodeRequested += OnAddNodeRequested;

            root.Q<Button>("new-button").clicked += CreateTree;
            _addButton.clicked += ShowAddMenu;
            root.Q<Button>("layout-button").clicked += AutoLayout;
            root.Q<Button>("frame-button").clicked += () => _canvas.FrameAll();
            root.Q<Button>("save-button").clicked += Save;

            root.schedule.Execute(RefreshDebug).Every(DebugRefreshMilliseconds);

            _built = true;
            ApplyAsset();
        }

        private void SetAsset(BehaviourTreeAsset asset)
        {
            if (asset == _asset && _built && _serialized != null)
            {
                return;
            }

            _asset = asset;
            if (_built)
            {
                ApplyAsset();
            }
        }

        private void ApplyAsset()
        {
            _treeField.SetValueWithoutNotify(_asset);
            _noticeArea.Clear();
            _emptyArea.Clear();

            if (_asset == null)
            {
                _serialized = null;
                _editorArea.style.display = DisplayStyle.None;
                _emptyArea.Add(new StudioEmptyState(
                    "No behaviour tree selected",
                    "Pick a tree in the field above, or press New to create one. You can also open one from its Inspector."));
                return;
            }

            _editorArea.style.display = DisplayStyle.Flex;
            if (_asset.Root == null)
            {
                Undo.RecordObject(_asset, "Add Root node");
                _asset.EnsureRoot();
                EditorUtility.SetDirty(_asset);
            }

            _serialized = new SerializedObject(_asset);
            RebuildAll();
            _canvas.schedule.Execute(() => _canvas.FrameAll()).StartingIn(60);
        }

        // ------------------------------------------------------------ Rebuilding

        private void RebuildAll()
        {
            if (_asset == null || _serialized == null)
            {
                return;
            }

            _serialized.Update();
            _canvas.SetNodes(_asset.Nodes);
            RebuildBlackboard();
            RebuildInspector(_canvas.SelectedNode);
            RefreshValidation();
        }

        private void RebuildBlackboard()
        {
            _blackboardArea.Clear();
            var container = new VisualElement();
            container.Add(new PropertyField(_serialized.FindProperty("_blackboard"), "Values"));
            _blackboardArea.Add(container);
            container.Bind(_serialized);
            container.TrackSerializedObjectValue(_serialized, _ => RefreshValidation());
        }

        private void RebuildInspector(BtNode node)
        {
            _nodeInspector.Clear();
            if (node == null || _asset == null || _serialized == null)
            {
                _nodeInspector.Add(Dim("Select a node to edit its settings."));
                return;
            }

            var index = _asset.Nodes.IndexOf(node);
            if (index < 0)
            {
                _nodeInspector.Add(Dim("Select a node to edit its settings."));
                return;
            }

            var container = new VisualElement();
            var title = new Label(node.DisplayName);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            container.Add(title);

            var description = BtNodeInfo.DescriptionOf(node.GetType());
            if (!string.IsNullOrEmpty(description))
            {
                var text = Dim(description);
                text.style.whiteSpace = WhiteSpace.Normal;
                text.style.marginBottom = 4;
                container.Add(text);
            }

            _serialized.Update();
            var element = _serialized.FindProperty("_nodes").GetArrayElementAtIndex(index);
            var end = element.GetEndProperty();
            var iterator = element.Copy();
            var enterChildren = true;
            var any = false;
            while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, end))
            {
                enterChildren = false;
                any = true;
                container.Add(new PropertyField(iterator.Copy()));
            }

            if (!any)
            {
                container.Add(Dim("This node has no settings."));
            }

            _nodeInspector.Add(container);
            container.Bind(_serialized);
            container.TrackSerializedObjectValue(_serialized, _ => RefreshValidation());
        }

        private void RefreshValidation()
        {
            if (_asset == null)
            {
                return;
            }

            _issues = _asset.Validate();
            var worst = new Dictionary<string, BtIssueSeverity>();
            foreach (var issue in _issues)
            {
                if (issue.NodeId == null)
                {
                    continue;
                }

                if (!worst.TryGetValue(issue.NodeId, out var current) || issue.Severity > current)
                {
                    worst[issue.NodeId] = issue.Severity;
                }
            }

            foreach (var view in _canvas.Views)
            {
                view.SetIssue(worst.TryGetValue(view.Node.Id, out var severity) ? severity : (BtIssueSeverity?)null);
            }

            _issuesArea.Clear();
            if (_issues.Count == 0)
            {
                _issuesArea.Add(Dim("No problems found."));
                return;
            }

            foreach (var issue in _issues)
            {
                var label = new Label(issue.Message);
                label.AddToClassList("bt-issue");
                label.AddToClassList(issue.Severity == BtIssueSeverity.Error ? "bt-issue--error" : "bt-issue--warning");
                var nodeId = issue.NodeId;
                if (nodeId != null)
                {
                    label.tooltip = "Click to show the node.";
                    label.RegisterCallback<PointerDownEvent>(evt =>
                    {
                        _canvas.Select(nodeId, true);
                        _canvas.Reveal(nodeId);
                    });
                }

                _issuesArea.Add(label);
            }
        }

        // ---------------------------------------------------------------- Changes

        private void Mutate(string undoName, Action change)
        {
            if (_asset == null)
            {
                return;
            }

            Undo.RecordObject(_asset, undoName);
            change();
            EditorUtility.SetDirty(_asset);
            RebuildAll();
        }

        private void OnNodeDragStarted(BtNode node)
        {
            if (_asset != null)
            {
                Undo.RecordObject(_asset, "Move node");
            }
        }

        private void OnNodeDragEnded()
        {
            if (_asset == null)
            {
                return;
            }

            BtGraph.SortChildrenByPosition(_asset.Nodes);
            EditorUtility.SetDirty(_asset);
            _serialized.Update();
            RefreshValidation();
            _canvas.RedrawEdges();
        }

        private void OnConnectionRequested(string parentId, string childId)
        {
            string error = null;
            Mutate("Connect nodes", () =>
            {
                if (BtGraph.TryConnect(_asset.Nodes, parentId, childId, out error))
                {
                    BtGraph.SortChildrenByPosition(_asset.Nodes);
                }
            });

            if (error != null)
            {
                ShowNotice(error);
            }
            else
            {
                _noticeArea.Clear();
            }
        }

        private void OnDeleteRequested(string nodeId)
        {
            var node = _asset != null ? _asset.Find(nodeId) : null;
            if (node == null)
            {
                return;
            }

            if (node is BtRoot)
            {
                ShowNotice("The Root node cannot be deleted.");
                return;
            }

            Mutate("Delete node", () => _asset.RemoveNode(nodeId));
        }

        private void OnDisconnectRequested(string nodeId)
        {
            Mutate("Disconnect node", () => BtGraph.Disconnect(_asset.Nodes, nodeId));
        }

        private void OnAddNodeRequested(Type type, Vector2 position)
        {
            AddNode(type, position);
        }

        private void AddNode(Type type, Vector2 position)
        {
            if (_asset == null)
            {
                ShowNotice("Pick or create a tree first.");
                return;
            }

            BtNode created = null;
            Mutate("Add node", () => created = _asset.AddNode(type, position));
            if (created != null)
            {
                _canvas.Select(created.Id, true);
            }
        }

        private void ShowAddMenu()
        {
            if (_asset == null)
            {
                ShowNotice("Pick or create a tree first.");
                return;
            }

            var menu = new GenericMenu();
            var position = _canvas.ViewCentre();
            var step = 0;
            foreach (var info in BtNodeCatalog.All)
            {
                var type = info.Type;
                var at = position + new Vector2(step * 12f, step * 12f);
                menu.AddItem(new GUIContent(info.MenuPath), false, () => AddNode(type, at));
                step = (step + 1) % 8;
            }

            menu.DropDown(_addButton.worldBound);
        }

        private void AutoLayout()
        {
            Mutate("Auto layout", () => BtGraph.AutoLayout(_asset.Nodes, _asset.Root != null ? _asset.Root.Id : null));
            _canvas.schedule.Execute(() => _canvas.FrameAll()).StartingIn(30);
        }

        private void CreateTree()
        {
            var path = EditorUtility.SaveFilePanelInProject("Create a Behaviour Tree", "NewBehaviourTree", "asset", "Choose where to save the tree.");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var created = CreateInstance<BehaviourTreeAsset>();
            created.EnsureRoot();
            AssetDatabase.CreateAsset(created, path);
            AssetDatabase.SaveAssets();
            SetAsset(created);
        }

        private void Save()
        {
            if (_asset != null)
            {
                AssetDatabase.SaveAssetIfDirty(_asset);
            }
        }

        private void OnUndoRedo()
        {
            if (_built && _asset != null && _serialized != null)
            {
                RebuildAll();
            }
        }

        // ---------------------------------------------------------------- Debugging

        private void RefreshDebug()
        {
            if (_asset == null || _canvas == null)
            {
                return;
            }

            var runner = Application.isPlaying ? FindRunner() : null;
            if (runner == null)
            {
                if (_debugShown)
                {
                    _debugShown = false;
                    foreach (var view in _canvas.Views)
                    {
                        view.SetStatus(BtStatus.Inactive, false);
                    }

                    _canvas.RedrawEdges();
                }

                _debugTitle.style.display = DisplayStyle.None;
                _debugValues.style.display = DisplayStyle.None;
                return;
            }

            _debugShown = true;
            var live = BtGraph.Index(runner.Instance.Nodes);
            foreach (var view in _canvas.Views)
            {
                if (!live.TryGetValue(view.Node.Id, out var node))
                {
                    view.SetStatus(BtStatus.Inactive, false);
                    continue;
                }

                var status = node.IsRunning ? BtStatus.Running : node.LastStatus;
                view.SetStatus(status, Time.frameCount - node.LastTickFrame <= RecentFrames);
            }

            _debugTitle.text = "Live values - " + runner.name;
            _debugTitle.style.display = DisplayStyle.Flex;
            _debugValues.style.display = DisplayStyle.Flex;
            _debugValues.text = DescribeBlackboard(runner.Blackboard);
            _canvas.RedrawEdges();
        }

        private BehaviourTreeRunner FindRunner()
        {
            var selected = Selection.activeGameObject;
            if (selected != null)
            {
                var runner = selected.GetComponent<BehaviourTreeRunner>();
                if (IsRunningThisTree(runner))
                {
                    return runner;
                }
            }

            foreach (var candidate in UnityEngine.Object.FindObjectsByType<BehaviourTreeRunner>(FindObjectsInactive.Exclude))
            {
                if (IsRunningThisTree(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        private bool IsRunningThisTree(BehaviourTreeRunner runner)
        {
            return runner != null && runner.IsRunning && runner.Asset == _asset && runner.Instance != null;
        }

        private static string DescribeBlackboard(Blackboard blackboard)
        {
            if (blackboard == null || blackboard.Count == 0)
            {
                return "The blackboard is empty.";
            }

            var keys = new List<string>(blackboard.Keys);
            keys.Sort(StringComparer.Ordinal);
            var builder = new System.Text.StringBuilder();
            foreach (var key in keys)
            {
                builder.Append(key).Append(" = ").Append(blackboard.Describe(key)).Append('\n');
            }

            return builder.ToString().TrimEnd();
        }

        // ---------------------------------------------------------------- Helpers

        private static Label Dim(string text)
        {
            var label = new Label(text);
            label.style.opacity = 0.7f;
            label.style.whiteSpace = WhiteSpace.Normal;
            return label;
        }

        private void ShowNotice(string message)
        {
            _noticeArea.Clear();
            _noticeArea.Add(new HelpBox(message, HelpBoxMessageType.Warning));
        }
    }
}
