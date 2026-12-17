using System;
using Studio.Runtime.AI.BehaviourTree;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.BehaviourTree
{
    /// <summary>One node on the canvas: a coloured header with its name, and the two ports that connect it.</summary>
    public sealed class BtNodeView : VisualElement
    {
        public const float Width = 190f;
        private const float FallbackHeight = 54f;

        private readonly Label _title;
        private readonly Label _subtitle;

        public BtNodeView(BtNode node)
        {
            Node = node;
            Kind = BtNodeCatalog.KindOf(node);

            AddToClassList("bt-node");
            AddToClassList("bt-node--" + Kind.ToString().ToLowerInvariant());
            style.position = Position.Absolute;
            style.left = node.Position.x;
            style.top = node.Position.y;

            var header = new VisualElement();
            header.AddToClassList("bt-node__header");
            _title = new Label(node.DisplayName);
            _title.AddToClassList("bt-node__title");
            _title.pickingMode = PickingMode.Ignore;
            header.Add(_title);
            Add(header);

            _subtitle = new Label(BtNodeInfo.CategoryOf(node.GetType()));
            _subtitle.AddToClassList("bt-node__subtitle");
            _subtitle.pickingMode = PickingMode.Ignore;
            Add(_subtitle);

            InputPort = new VisualElement { name = "input-port" };
            InputPort.AddToClassList("bt-port");
            InputPort.AddToClassList("bt-port--input");
            InputPort.pickingMode = PickingMode.Ignore;
            InputPort.style.display = node.AcceptsParent ? DisplayStyle.Flex : DisplayStyle.None;
            Add(InputPort);

            OutputPort = new VisualElement { name = "output-port" };
            OutputPort.AddToClassList("bt-port");
            OutputPort.AddToClassList("bt-port--output");
            OutputPort.style.display = node.MaxChildren > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            Add(OutputPort);

            tooltip = BtNodeInfo.DescriptionOf(node.GetType());
            RegisterCallback<PointerDownEvent>(OnPointerDown);
        }

        public BtNode Node { get; }

        public BtNodeKind Kind { get; }

        public VisualElement InputPort { get; }

        public VisualElement OutputPort { get; }

        /// <summary>Raised when the pointer goes down on the node body (not on the output port).</summary>
        public event Action<BtNodeView, PointerDownEvent> NodePointerDown;

        /// <summary>Raised when the pointer goes down on the output port, to start a connection.</summary>
        public event Action<BtNodeView, PointerDownEvent> OutputPointerDown;

        public void SetSelected(bool selected)
        {
            EnableInClassList("bt-node--selected", selected);
        }

        public void SetIssue(BtIssueSeverity? severity)
        {
            EnableInClassList("bt-node--error", severity == BtIssueSeverity.Error);
            EnableInClassList("bt-node--warning", severity == BtIssueSeverity.Warning);
        }

        /// <summary>Shows what the node did in the last tick while debugging. Inactive clears the colours.</summary>
        public void SetStatus(BtStatus status, bool recent)
        {
            EnableInClassList("bt-node--running", status == BtStatus.Running);
            EnableInClassList("bt-node--success", status == BtStatus.Success && recent);
            EnableInClassList("bt-node--failure", status == BtStatus.Failure && recent);
        }

        public void RefreshPosition()
        {
            style.left = Node.Position.x;
            style.top = Node.Position.y;
        }

        /// <summary>The point where connections arrive, in canvas content coordinates.</summary>
        public Vector2 InputAnchor => Node.Position + new Vector2(Width * 0.5f, 0f);

        /// <summary>The point where connections leave, in canvas content coordinates.</summary>
        public Vector2 OutputAnchor
        {
            get
            {
                var height = resolvedStyle.height;
                return Node.Position + new Vector2(Width * 0.5f, float.IsNaN(height) || height < 1f ? FallbackHeight : height);
            }
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            var onOutputPort = evt.target is VisualElement target && (target == OutputPort || OutputPort.Contains(target));
            if (onOutputPort && evt.button == 0)
            {
                OutputPointerDown?.Invoke(this, evt);
            }
            else
            {
                NodePointerDown?.Invoke(this, evt);
            }
        }
    }
}
