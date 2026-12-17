using System;
using UnityEngine.UIElements;

namespace Studio.Runtime.UIKit
{
    /// <summary>
    /// A modal confirmation dialog. Put it once at the end of a screen, then either open it from code with
    /// <see cref="Open(string, string, Action, Action, string, string)"/> or name a button in <c>open-button</c> to open it
    /// with that button's text, message and labels. Escape or the gamepad Back button cancels it.
    /// </summary>
    /// <remarks>
    /// The dialog covers the screen, but UI Toolkit has no focus trap: keyboard and gamepad navigation can still
    /// reach the controls behind it, so keep the dialog's own buttons as the only thing the player is asked to press.
    /// </remarks>
    [UxmlElement]
    public partial class StudioDialog : VisualElement
    {
        private readonly Label _titleLabel;
        private readonly Label _messageLabel;
        private readonly Button _confirmButton;
        private readonly Button _cancelButton;
        private Action _onConfirm;
        private Action _onCancel;
        private Button _opener;
        private string _title = "Confirm";
        private string _message = string.Empty;
        private string _confirmText = "OK";
        private string _cancelText = "Cancel";
        private bool _showCancel = true;

        public StudioDialog()
        {
            AddToClassList("sk-dialog");

            var panel = new VisualElement { name = "panel" };
            panel.AddToClassList("sk-dialog__panel");

            _titleLabel = new Label { name = "title" };
            _titleLabel.AddToClassList("sk-dialog__title");
            _messageLabel = new Label { name = "message" };
            _messageLabel.AddToClassList("sk-dialog__message");

            var buttons = new VisualElement { name = "buttons" };
            buttons.AddToClassList("sk-dialog__buttons");

            _cancelButton = new Button(() => Finish(false)) { name = "cancel" };
            _cancelButton.AddToClassList("sk-button");
            _confirmButton = new Button(() => Finish(true)) { name = "confirm" };
            _confirmButton.AddToClassList("sk-button");
            _confirmButton.AddToClassList("sk-button--primary");

            buttons.Add(_cancelButton);
            buttons.Add(_confirmButton);
            panel.Add(_titleLabel);
            panel.Add(_messageLabel);
            panel.Add(buttons);
            Add(panel);

            RegisterCallback<NavigationCancelEvent>(OnNavigationCancel);
            RegisterCallback<AttachToPanelEvent>(_ => schedule.Execute(ConnectOpener));
            RegisterCallback<DetachFromPanelEvent>(_ => DisconnectOpener());

            ApplyTexts();
        }

        /// <summary>Raised when the player confirms, in addition to the callback given to <c>Open</c>.</summary>
        public event Action Confirmed;

        /// <summary>Raised when the player cancels (Cancel button, Escape or Back), in addition to the callback given to <c>Open</c>.</summary>
        public event Action Cancelled;

        [UxmlAttribute("title")]
        public string Title
        {
            get => _title;
            set
            {
                _title = value;
                ApplyTexts();
            }
        }

        [UxmlAttribute("message")]
        public string Message
        {
            get => _message;
            set
            {
                _message = value;
                ApplyTexts();
            }
        }

        [UxmlAttribute("confirm-text")]
        public string ConfirmText
        {
            get => _confirmText;
            set
            {
                _confirmText = value;
                ApplyTexts();
            }
        }

        [UxmlAttribute("cancel-text")]
        public string CancelText
        {
            get => _cancelText;
            set
            {
                _cancelText = value;
                ApplyTexts();
            }
        }

        /// <summary>False for a notice with a single OK button.</summary>
        [UxmlAttribute("show-cancel")]
        public bool ShowCancel
        {
            get => _showCancel;
            set
            {
                _showCancel = value;
                ApplyTexts();
            }
        }

        /// <summary>Name of a button (anywhere in the same panel) that opens this dialog when clicked.</summary>
        [UxmlAttribute("open-button")]
        public string OpenButton { get; set; }

        public bool IsOpen => ClassListContains("sk-dialog--open");

        /// <summary>Opens the dialog with the texts it already has.</summary>
        public void Open() => Open(null, null, null, null, null, null);

        /// <summary>Opens the dialog. Texts left null keep their current value.</summary>
        public void Open(string title, string message, Action onConfirm, Action onCancel = null, string confirmText = null, string cancelText = null)
        {
            if (title != null)
            {
                _title = title;
            }

            if (message != null)
            {
                _message = message;
            }

            if (confirmText != null)
            {
                _confirmText = confirmText;
            }

            if (cancelText != null)
            {
                _cancelText = cancelText;
            }

            _onConfirm = onConfirm;
            _onCancel = onCancel;
            ApplyTexts();

            AddToClassList("sk-dialog--open");
            schedule.Execute(() => _confirmButton.Focus());
        }

        public void Close()
        {
            RemoveFromClassList("sk-dialog--open");
            _onConfirm = null;
            _onCancel = null;
        }

        private void Finish(bool confirmed)
        {
            var callback = confirmed ? _onConfirm : _onCancel;
            Close();

            callback?.Invoke();
            if (confirmed)
            {
                Confirmed?.Invoke();
            }
            else
            {
                Cancelled?.Invoke();
            }
        }

        private void OnNavigationCancel(NavigationCancelEvent evt)
        {
            if (!IsOpen)
            {
                return;
            }

            // Back closes only the dialog, not the screen behind it.
            evt.StopPropagation();
            Finish(false);
        }

        private void ApplyTexts()
        {
            _titleLabel.text = _title;
            _messageLabel.text = _message;
            _confirmButton.text = _confirmText;
            _cancelButton.text = _cancelText;
            _cancelButton.style.display = _showCancel ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void ConnectOpener()
        {
            DisconnectOpener();

            if (string.IsNullOrEmpty(OpenButton) || panel == null)
            {
                return;
            }

            _opener = panel.visualTree.Q<Button>(OpenButton);
            if (_opener != null)
            {
                _opener.clicked += Open;
            }
        }

        private void DisconnectOpener()
        {
            if (_opener != null)
            {
                _opener.clicked -= Open;
                _opener = null;
            }
        }
    }
}
