using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Runtime.UIKit
{
    /// <summary>
    /// Shows the <c>tooltip</c> text of an element in a small box next to the pointer after a short delay.
    /// UI Toolkit only draws tooltips inside the Editor, so in a game they need this.
    /// </summary>
    public sealed class StudioTooltipManipulator : Manipulator
    {
        private const long DelayMilliseconds = 450;
        private const float OffsetX = 14f;
        private const float OffsetY = 18f;
        private const float EstimatedWidth = 330f;

        private VisualElement _tip;
        private Vector2 _pointer;
        private IVisualElementScheduledItem _pending;

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerEnterEvent>(OnPointerEnter);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            target.RegisterCallback<PointerLeaveEvent>(OnPointerLeave);
            target.RegisterCallback<PointerDownEvent>(OnPointerDown);
            target.RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerEnterEvent>(OnPointerEnter);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
            target.UnregisterCallback<PointerLeaveEvent>(OnPointerLeave);
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown);
            target.UnregisterCallback<DetachFromPanelEvent>(OnDetach);
            Hide();
        }

        private void OnPointerEnter(PointerEnterEvent evt)
        {
            _pointer = evt.position;
            Hide();

            if (string.IsNullOrEmpty(target.tooltip))
            {
                return;
            }

            _pending = target.schedule.Execute(Show).StartingIn(DelayMilliseconds);
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            _pointer = evt.position;
            if (_tip != null)
            {
                Place();
            }
        }

        private void OnPointerLeave(PointerLeaveEvent evt) => Hide();

        private void OnPointerDown(PointerDownEvent evt) => Hide();

        private void OnDetach(DetachFromPanelEvent evt) => Hide();

        private void Show()
        {
            if (target.panel == null || string.IsNullOrEmpty(target.tooltip))
            {
                return;
            }

            _tip = new Label(target.tooltip) { pickingMode = PickingMode.Ignore };
            _tip.AddToClassList("sk-tooltip");
            target.panel.visualTree.Add(_tip);
            Place();
        }

        private void Place()
        {
            var bounds = target.panel.visualTree.layout;
            var x = _pointer.x + OffsetX;
            if (bounds.width > EstimatedWidth)
            {
                x = Mathf.Min(x, bounds.width - EstimatedWidth);
            }

            _tip.style.left = Mathf.Max(0f, x);
            _tip.style.top = _pointer.y + OffsetY;
        }

        private void Hide()
        {
            if (_pending != null)
            {
                _pending.Pause();
                _pending = null;
            }

            if (_tip != null)
            {
                _tip.RemoveFromHierarchy();
                _tip = null;
            }
        }
    }

    /// <summary>Helper to give every element that has a <c>tooltip</c> the game tooltip.</summary>
    public static class StudioTooltip
    {
        private const string MarkerClass = "sk-has-tooltip";

        /// <summary>Attaches the tooltip behaviour to every element under <paramref name="root"/> with a non-empty <c>tooltip</c>. Safe to call again.</summary>
        public static void AttachAll(VisualElement root)
        {
            if (root == null)
            {
                return;
            }

            root.Query<VisualElement>().ForEach(element =>
            {
                if (!string.IsNullOrEmpty(element.tooltip) && !element.ClassListContains(MarkerClass))
                {
                    element.AddToClassList(MarkerClass);
                    element.AddManipulator(new StudioTooltipManipulator());
                }
            });
        }
    }
}
