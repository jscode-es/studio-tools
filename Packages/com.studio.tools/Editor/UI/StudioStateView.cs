using System;
using UnityEngine.UIElements;

namespace Studio.Editor.UI
{
    /// <summary>
    /// The three states a list or a tool can be in besides showing content: loading (with a Cancel button when the work can be
    /// stopped), empty and failed. Each one can offer a button that fixes it, so the user is never left in a dead end.
    /// Add it once, then call <c>ShowLoading</c>, <c>ShowEmpty</c>, <c>ShowError</c> or <c>Hide</c>.
    /// </summary>
    public sealed class StudioStateView : VisualElement
    {
        public enum StateKind
        {
            Hidden = 0,
            Loading = 1,
            Empty = 2,
            Error = 3,
        }

        private readonly Label _title;
        private readonly Label _message;
        private readonly ProgressBar _progress;
        private readonly VisualElement _buttons;
        private readonly Button _action;
        private readonly Button _cancel;
        private Action _onAction;
        private Action _onCancel;

        public StudioStateView()
        {
            AddToClassList("studio-state");

            _title = new Label();
            _title.AddToClassList("studio-state__title");
            Add(_title);

            _message = new Label();
            _message.AddToClassList("studio-state__message");
            Add(_message);

            _progress = new ProgressBar();
            _progress.AddToClassList("studio-state__progress");
            Add(_progress);

            _buttons = new VisualElement();
            _buttons.AddToClassList("studio-state__buttons");
            Add(_buttons);

            _action = new Button(() => _onAction?.Invoke());
            _buttons.Add(_action);
            _cancel = new Button(() => _onCancel?.Invoke()) { text = "Cancel" };
            _buttons.Add(_cancel);

            Hide();
        }

        public StateKind Kind { get; private set; }

        public string Title => _title.text;

        public string Message => _message.text;

        public bool HasProgress => _progress.style.display != DisplayStyle.None;

        public bool CanCancel => _cancel.style.display != DisplayStyle.None;

        public bool HasAction => _action.style.display != DisplayStyle.None;

        public string ActionLabel => _action.text;

        /// <summary>
        /// Work is running. Give <paramref name="onCancel"/> when it can be stopped and a Cancel button shows. Give
        /// <paramref name="progress01"/> (0 to 1) for a bar; leave it out when the length is unknown.
        /// </summary>
        public void ShowLoading(string message, Action onCancel = null, float? progress01 = null)
        {
            Apply(StateKind.Loading, "Working", message, null, null, onCancel, progress01);
        }

        /// <summary>Updates the bar of a loading state without changing anything else.</summary>
        public void SetProgress(float progress01)
        {
            if (Kind != StateKind.Loading)
            {
                return;
            }

            _progress.style.display = DisplayStyle.Flex;
            _progress.value = Clamp(progress01) * 100f;
        }

        /// <summary>There is nothing to show. Say why and, when possible, give the button that fills it.</summary>
        public void ShowEmpty(string title, string message, string actionLabel = null, Action action = null)
        {
            Apply(StateKind.Empty, title, message, actionLabel, action, null, null);
        }

        /// <summary>Something failed. Say what happened and, when possible, give the button that retries or fixes it.</summary>
        public void ShowError(string message, string actionLabel = null, Action action = null, string title = "Something went wrong")
        {
            Apply(StateKind.Error, title, message, actionLabel, action, null, null);
        }

        public void Hide()
        {
            Apply(StateKind.Hidden, string.Empty, string.Empty, null, null, null, null);
        }

        private void Apply(StateKind kind, string title, string message, string actionLabel, Action action, Action cancel, float? progress01)
        {
            Kind = kind;
            _onAction = action;
            _onCancel = cancel;

            _title.text = title ?? string.Empty;
            _message.text = message ?? string.Empty;
            _action.text = actionLabel ?? string.Empty;

            style.display = kind == StateKind.Hidden ? DisplayStyle.None : DisplayStyle.Flex;
            EnableInClassList("studio-state--loading", kind == StateKind.Loading);
            EnableInClassList("studio-state--empty", kind == StateKind.Empty);
            EnableInClassList("studio-state--error", kind == StateKind.Error);

            _title.style.display = string.IsNullOrEmpty(title) ? DisplayStyle.None : DisplayStyle.Flex;
            _message.style.display = string.IsNullOrEmpty(message) ? DisplayStyle.None : DisplayStyle.Flex;

            var hasAction = action != null && !string.IsNullOrEmpty(actionLabel);
            _action.style.display = hasAction ? DisplayStyle.Flex : DisplayStyle.None;
            _cancel.style.display = cancel != null ? DisplayStyle.Flex : DisplayStyle.None;
            _buttons.style.display = hasAction || cancel != null ? DisplayStyle.Flex : DisplayStyle.None;

            if (progress01.HasValue)
            {
                _progress.style.display = DisplayStyle.Flex;
                _progress.value = Clamp(progress01.Value) * 100f;
            }
            else
            {
                _progress.style.display = DisplayStyle.None;
            }
        }

        private static float Clamp(float value)
        {
            return value < 0f ? 0f : value > 1f ? 1f : value;
        }
    }
}
