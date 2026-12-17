using System;
using System.Collections.Generic;
using Studio.Runtime.AI.BehaviourTree;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.BehaviourTree
{
    /// <summary>
    /// The drawing surface of the editor: nodes you can drag, connections you can draw from a node's bottom port, a
    /// background you can pan with the middle button or by dragging, and zoom with the wheel. It only shows and reports
    /// what the user did; the window changes the asset.
    /// </summary>
    public sealed class BtCanvas : VisualElement
    {
        private const float MinZoom = 0.3f;
        private const float MaxZoom = 1.5f;
        private const float DragThreshold = 4f;

        private enum Mode
        {
            None,
            Pan,
            DragNode,
            Link,
        }

        private readonly VisualElement _edges;
        private readonly VisualElement _content;
        private readonly Dictionary<string, BtNodeView> _views = new Dictionary<string, BtNodeView>();

        private IReadOnlyList<BtNode> _nodes = new List<BtNode>();
        private Vector2 _pan = new Vector2(240f, 60f);
        private float _zoom = 1f;
        private BtNodeView _selected;

        private Mode _mode;
        private int _pointerId = -1;
        private Vector2 _lastPointer;
        private Vector2 _downPointer;
        private bool _movedPastThreshold;
        private BtNodeView _dragView;
        private BtNodeView _linkSource;
        private Vector2 _linkEnd;
        private bool _dragRecorded;

        public BtCanvas()
        {
            AddToClassList("bt-canvas");
            focusable = true;
            style.overflow = Overflow.Hidden;

            _edges = new VisualElement { pickingMode = PickingMode.Ignore };
            _edges.AddToClassList("bt-edges");
            _edges.generateVisualContent += DrawEdges;
            Add(_edges);

            _content = new VisualElement { pickingMode = PickingMode.Ignore };
            _content.AddToClassList("bt-content");
            Add(_content);

            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
            RegisterCallback<PointerCaptureOutEvent>(evt => EndInteraction(false));
            RegisterCallback<WheelEvent>(OnWheel);
            RegisterCallback<KeyDownEvent>(OnKeyDown);
            RegisterCallback<GeometryChangedEvent>(evt => _edges.MarkDirtyRepaint());
            this.AddManipulator(new ContextualMenuManipulator(OnContextMenu));

            ApplyTransform();
        }

        /// <summary>A node was clicked, or null when the background was.</summary>
        public event Action<BtNode> SelectionChanged;

        /// <summary>The user is about to move a node: record Undo now.</summary>
        public event Action<BtNode> NodeDragStarted;

        /// <summary>The user let go of a dragged node.</summary>
        public event Action NodeDragEnded;

        /// <summary>The user drew a connection from the first node (parent) to the second (child).</summary>
        public event Action<string, string> ConnectionRequested;

        public event Action<string> DeleteRequested;

        public event Action<string> DisconnectRequested;

        /// <summary>The background menu was used to add a node of this type at a canvas position.</summary>
        public event Action<Type, Vector2> AddNodeRequested;

        public BtNode SelectedNode => _selected?.Node;

        /// <summary>Shows the nodes of a tree. Keeps the selection when the node still exists.</summary>
        public void SetNodes(IReadOnlyList<BtNode> nodes)
        {
            var selectedId = _selected?.Node.Id;
            _nodes = nodes ?? new List<BtNode>();

            _content.Clear();
            _views.Clear();
            _selected = null;

            for (var i = 0; i < _nodes.Count; i++)
            {
                var node = _nodes[i];
                if (node == null)
                {
                    continue;
                }

                var view = new BtNodeView(node);
                view.NodePointerDown += OnNodePointerDown;
                view.OutputPointerDown += OnOutputPointerDown;
                _views[node.Id] = view;
                _content.Add(view);
            }

            if (selectedId != null && _views.TryGetValue(selectedId, out var again))
            {
                _selected = again;
                again.SetSelected(true);
            }

            _edges.MarkDirtyRepaint();
        }

        public bool TryGetView(string nodeId, out BtNodeView view) => _views.TryGetValue(nodeId, out view);

        public IEnumerable<BtNodeView> Views => _views.Values;

        public void RedrawEdges() => _edges.MarkDirtyRepaint();

        public void Select(string nodeId, bool notify)
        {
            SetSelection(nodeId != null && _views.TryGetValue(nodeId, out var view) ? view : null, notify);
        }

        /// <summary>Moves the view so the node is in the middle of the canvas.</summary>
        public void Reveal(string nodeId)
        {
            if (!_views.TryGetValue(nodeId, out var view))
            {
                return;
            }

            var centre = new Vector2(resolvedStyle.width, resolvedStyle.height) * 0.5f;
            _pan = centre - (view.Node.Position + new Vector2(BtNodeView.Width * 0.5f, 30f)) * _zoom;
            ApplyTransform();
        }

        /// <summary>Fits the whole tree in the canvas.</summary>
        public void FrameAll()
        {
            if (_views.Count == 0 || resolvedStyle.width < 10f || resolvedStyle.height < 10f)
            {
                return;
            }

            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var view in _views.Values)
            {
                min = Vector2.Min(min, view.Node.Position);
                max = Vector2.Max(max, view.Node.Position + new Vector2(BtNodeView.Width, 70f));
            }

            var size = max - min;
            var margin = 60f;
            var zoomX = (resolvedStyle.width - 2f * margin) / Mathf.Max(size.x, 1f);
            var zoomY = (resolvedStyle.height - 2f * margin) / Mathf.Max(size.y, 1f);
            _zoom = Mathf.Clamp(Mathf.Min(zoomX, zoomY, 1f), MinZoom, MaxZoom);
            var centre = new Vector2(resolvedStyle.width, resolvedStyle.height) * 0.5f;
            _pan = centre - (min + size * 0.5f) * _zoom;
            ApplyTransform();
        }

        /// <summary>The middle of the visible area, in canvas content coordinates, for placing a new node.</summary>
        public Vector2 ViewCentre()
        {
            var centre = new Vector2(resolvedStyle.width, resolvedStyle.height) * 0.5f;
            return ToContent(centre) - new Vector2(BtNodeView.Width * 0.5f, 0f);
        }

        // ---------------------------------------------------------------- Drawing

        private void DrawEdges(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            painter.lineCap = LineCap.Round;

            foreach (var view in _views.Values)
            {
                var node = view.Node;
                for (var i = 0; i < node.ChildIds.Count; i++)
                {
                    if (!_views.TryGetValue(node.ChildIds[i], out var child))
                    {
                        continue;
                    }

                    var running = child.Node.IsRunning && Application.isPlaying;
                    DrawCurve(painter, ToLocal(view.OutputAnchor), ToLocal(child.InputAnchor), running);
                }
            }

            if (_mode == Mode.Link && _linkSource != null)
            {
                DrawCurve(painter, ToLocal(_linkSource.OutputAnchor), _linkEnd, false);
            }
        }

        private void DrawCurve(Painter2D painter, Vector2 from, Vector2 to, bool highlighted)
        {
            var reach = Mathf.Max(40f * _zoom, Mathf.Abs(to.y - from.y) * 0.5f);
            painter.lineWidth = Mathf.Max(1.5f, (highlighted ? 3.5f : 2.5f) * _zoom);
            painter.strokeColor = highlighted ? new Color(0.98f, 0.8f, 0.2f) : new Color(0.55f, 0.65f, 0.8f, 0.9f);
            painter.BeginPath();
            painter.MoveTo(from);
            painter.BezierCurveTo(from + new Vector2(0f, reach), to - new Vector2(0f, reach), to);
            painter.Stroke();
        }

        private void ApplyTransform()
        {
            _content.style.transformOrigin = new TransformOrigin(0f, 0f);
            _content.style.translate = new Translate(_pan.x, _pan.y);
            _content.style.scale = new Scale(new Vector3(_zoom, _zoom, 1f));
            _edges.MarkDirtyRepaint();
        }

        private Vector2 ToLocal(Vector2 contentPoint) => _pan + contentPoint * _zoom;

        private Vector2 ToContent(Vector2 localPoint) => (localPoint - _pan) / _zoom;

        // ------------------------------------------------------------ Interaction

        private void SetSelection(BtNodeView view, bool notify)
        {
            if (_selected != null)
            {
                _selected.SetSelected(false);
            }

            _selected = view;
            if (_selected != null)
            {
                _selected.SetSelected(true);
            }

            if (notify)
            {
                SelectionChanged?.Invoke(_selected?.Node);
            }
        }

        private void BeginInteraction(Mode mode, PointerDownEvent evt)
        {
            _mode = mode;
            _pointerId = evt.pointerId;
            _lastPointer = this.WorldToLocal(evt.position);
            _downPointer = _lastPointer;
            _movedPastThreshold = false;
            _dragRecorded = false;
            this.CapturePointer(_pointerId);
            Focus();
            evt.StopPropagation();
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (_mode != Mode.None)
            {
                return;
            }

            // Only the background reaches here: nodes handle their own pointer events and stop them.
            if (evt.button == 2 || evt.button == 0)
            {
                if (evt.button == 0)
                {
                    SetSelection(null, true);
                }

                BeginInteraction(Mode.Pan, evt);
            }
        }

        private void OnNodePointerDown(BtNodeView view, PointerDownEvent evt)
        {
            if (_mode != Mode.None)
            {
                return;
            }

            if (evt.button == 0)
            {
                SetSelection(view, true);
                _dragView = view;
                BeginInteraction(Mode.DragNode, evt);
            }
            else if (evt.button == 1)
            {
                SetSelection(view, true);
            }
        }

        private void OnOutputPointerDown(BtNodeView view, PointerDownEvent evt)
        {
            if (_mode != Mode.None)
            {
                return;
            }

            SetSelection(view, true);
            _linkSource = view;
            BeginInteraction(Mode.Link, evt);
            _linkEnd = _lastPointer;
            _edges.MarkDirtyRepaint();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (_mode == Mode.None || evt.pointerId != _pointerId)
            {
                return;
            }

            var local = this.WorldToLocal(evt.position);
            var delta = local - _lastPointer;
            _lastPointer = local;
            if (!_movedPastThreshold && (local - _downPointer).magnitude < DragThreshold)
            {
                return;
            }

            _movedPastThreshold = true;
            switch (_mode)
            {
                case Mode.Pan:
                    _pan += delta;
                    ApplyTransform();
                    break;

                case Mode.DragNode:
                    if (!_dragRecorded)
                    {
                        _dragRecorded = true;
                        NodeDragStarted?.Invoke(_dragView.Node);
                    }

                    _dragView.Node.Position += delta / _zoom;
                    _dragView.RefreshPosition();
                    _edges.MarkDirtyRepaint();
                    break;

                case Mode.Link:
                    _linkEnd = local;
                    _edges.MarkDirtyRepaint();
                    break;
            }

            evt.StopPropagation();
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (_mode == Mode.None || evt.pointerId != _pointerId)
            {
                return;
            }

            var connect = _mode == Mode.Link ? (source: _linkSource, target: ViewAt(evt.position)) : default;
            var dragged = _mode == Mode.DragNode && _dragRecorded;
            EndInteraction(true);

            if (connect.source != null && connect.target != null && connect.source != connect.target)
            {
                ConnectionRequested?.Invoke(connect.source.Node.Id, connect.target.Node.Id);
            }

            if (dragged)
            {
                NodeDragEnded?.Invoke();
            }

            evt.StopPropagation();
        }

        private void EndInteraction(bool releaseCapture)
        {
            if (_mode == Mode.None)
            {
                return;
            }

            var id = _pointerId;
            _mode = Mode.None;
            _pointerId = -1;
            _dragView = null;
            _linkSource = null;
            if (releaseCapture && this.HasPointerCapture(id))
            {
                this.ReleasePointer(id);
            }

            _edges.MarkDirtyRepaint();
        }

        private BtNodeView ViewAt(Vector2 worldPoint)
        {
            foreach (var view in _views.Values)
            {
                if (view.worldBound.Contains(worldPoint))
                {
                    return view;
                }
            }

            return null;
        }

        private void OnWheel(WheelEvent evt)
        {
            var local = this.WorldToLocal(evt.mousePosition);
            var before = ToContent(local);
            var factor = evt.delta.y > 0f ? 0.9f : 1.1f;
            _zoom = Mathf.Clamp(_zoom * factor, MinZoom, MaxZoom);
            _pan = local - before * _zoom;
            ApplyTransform();
            evt.StopPropagation();
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if ((evt.keyCode == KeyCode.Delete || evt.keyCode == KeyCode.Backspace) && _selected != null)
            {
                DeleteRequested?.Invoke(_selected.Node.Id);
                evt.StopPropagation();
            }
            else if (evt.keyCode == KeyCode.F)
            {
                FrameAll();
                evt.StopPropagation();
            }
        }

        private void OnContextMenu(ContextualMenuPopulateEvent evt)
        {
            var targetView = (evt.target as VisualElement)?.GetFirstAncestorOfType<BtNodeView>();
            if (targetView == null && evt.target is BtNodeView directView)
            {
                targetView = directView;
            }

            if (targetView != null)
            {
                var node = targetView.Node;
                var id = node.Id;
                evt.menu.AppendAction(
                    "Disconnect from parent",
                    action => DisconnectRequested?.Invoke(id),
                    node.AcceptsParent ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled);
                evt.menu.AppendAction(
                    "Delete",
                    action => DeleteRequested?.Invoke(id),
                    node is BtRoot ? DropdownMenuAction.Status.Disabled : DropdownMenuAction.Status.Normal);
                return;
            }

            var position = ToContent(this.WorldToLocal(evt.mousePosition)) - new Vector2(BtNodeView.Width * 0.5f, 0f);
            foreach (var info in BtNodeCatalog.All)
            {
                var type = info.Type;
                evt.menu.AppendAction("Add node/" + info.MenuPath, action => AddNodeRequested?.Invoke(type, position));
            }

            evt.menu.AppendSeparator();
            evt.menu.AppendAction("Frame all (F)", action => FrameAll());
        }
    }
}
