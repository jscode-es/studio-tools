using System;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Studio.Editor.UI
{
    /// <summary>
    /// The bar of actions of a window. Put it above the scrolling content, not inside it, so the actions stay in view
    /// while the content scrolls. Its buttons wrap onto a second line in a narrow window instead of being cut.
    /// </summary>
    public sealed class StudioToolbar : VisualElement
    {
        public StudioToolbar()
        {
            AddToClassList("studio-toolbar");
        }

        public Button AddButton(string text, Action onClick, string tooltip = null)
        {
            var button = new Button(onClick) { text = text, tooltip = tooltip };
            Add(button);
            return button;
        }

        /// <summary>A search box that takes the free width. <paramref name="onChanged"/> receives the text on every change.</summary>
        public ToolbarSearchField AddSearch(Action<string> onChanged, string initial = "")
        {
            var search = new ToolbarSearchField { value = initial ?? string.Empty };
            search.AddToClassList("studio-toolbar__search");
            search.RegisterValueChangedCallback(evt => onChanged?.Invoke(evt.newValue ?? string.Empty));
            Add(search);
            return search;
        }

        public Toggle AddToggle(string label, bool value, Action<bool> onChanged, string tooltip = null)
        {
            var toggle = new Toggle(label) { value = value, tooltip = tooltip };
            toggle.RegisterValueChangedCallback(evt => onChanged?.Invoke(evt.newValue));
            Add(toggle);
            return toggle;
        }

        /// <summary>Pushes what is added after it to the right edge.</summary>
        public VisualElement AddSpacer()
        {
            var spacer = new VisualElement();
            spacer.AddToClassList("studio-toolbar__spacer");
            Add(spacer);
            return spacer;
        }
    }
}
