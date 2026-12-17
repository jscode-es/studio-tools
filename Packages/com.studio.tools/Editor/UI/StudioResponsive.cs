using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.UI
{
    /// <summary>
    /// Makes a Studio window adapt to its size. It marks the window root with
    /// <c>studio-window</c> and, as the window is resized, with <c>studio-narrow</c> and
    /// <c>studio-compact</c>. Style sheets use those classes to wrap rows, stack panels and
    /// hide secondary columns. Scroll views only scroll vertically, so text is never pushed
    /// out of sight behind a horizontal scroll bar.
    /// </summary>
    public static class StudioResponsive
    {
        public const string WindowClass = "studio-window";
        public const string NarrowClass = "studio-narrow";
        public const string CompactClass = "studio-compact";

        /// <summary>Add this class to a scroll view that really needs to scroll sideways, such as a canvas.</summary>
        public const string ScrollBothClass = "studio-scroll-both";

        public const float NarrowWidth = 560f;
        public const float CompactWidth = 380f;

        /// <summary>Classifies a width in pixels. A width that is not laid out yet counts as regular.</summary>
        public static StudioWidthClass Classify(float width)
        {
            if (width <= 0f)
            {
                return StudioWidthClass.Regular;
            }

            if (width < CompactWidth)
            {
                return StudioWidthClass.Compact;
            }

            return width < NarrowWidth ? StudioWidthClass.Narrow : StudioWidthClass.Regular;
        }

        /// <summary>Starts adapting <paramref name="root"/> to its width. Calling it twice has no extra effect.</summary>
        public static void Install(VisualElement root)
        {
            if (root == null || root.ClassListContains(WindowClass))
            {
                return;
            }

            root.AddToClassList(WindowClass);
            root.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                if (!Mathf.Approximately(evt.oldRect.width, evt.newRect.width))
                {
                    Refresh(root, evt.newRect.width);
                }
            });

            root.schedule.Execute(() => Refresh(root, root.layout.width)).ExecuteLater(0);
        }

        /// <summary>Applies the width classes for <paramref name="width"/> and keeps scroll views vertical.</summary>
        public static void Refresh(VisualElement root, float width)
        {
            var widthClass = Classify(width);
            root.EnableInClassList(NarrowClass, widthClass != StudioWidthClass.Regular);
            root.EnableInClassList(CompactClass, widthClass == StudioWidthClass.Compact);
            KeepScrollingVertical(root);
        }

        /// <summary>Turns off horizontal scrolling in every scroll view that did not ask for it.</summary>
        public static void KeepScrollingVertical(VisualElement root)
        {
            root.Query<ScrollView>().ForEach(view =>
            {
                if (view.ClassListContains(ScrollBothClass))
                {
                    return;
                }

                if (view.mode == ScrollViewMode.VerticalAndHorizontal)
                {
                    view.mode = ScrollViewMode.Vertical;
                }

                if (view.horizontalScrollerVisibility != ScrollerVisibility.Hidden)
                {
                    view.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
                }
            });
        }
    }
}
