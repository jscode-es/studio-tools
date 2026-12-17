using UnityEngine.UIElements;

namespace Studio.Editor.UI
{
    /// <summary>Reusable placeholder for lists without content or without search results.</summary>
    public sealed class StudioEmptyState : VisualElement
    {
        public StudioEmptyState(string title, string message)
        {
            AddToClassList("studio-empty-state");

            var titleLabel = new Label(title);
            titleLabel.AddToClassList("studio-empty-state__title");
            Add(titleLabel);

            var messageLabel = new Label(message);
            messageLabel.AddToClassList("studio-empty-state__message");
            Add(messageLabel);
        }
    }
}
