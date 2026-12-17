using UnityEngine;
using UnityEngine.InputSystem;

namespace Studio.Runtime.Interaction
{
    /// <summary>
    /// Reads the "use" button from the Input System: E on the keyboard and the west button on a gamepad. The actions
    /// are built in code, so no Input Actions asset is needed. Put it on the same object as the <see cref="Interactor"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/Interaction/Studio Interaction Input")]
    public sealed class StudioInteractionInput : MonoBehaviour, IInteractionInput
    {
        [SerializeField] private string _keyboardBinding = "<Keyboard>/e";
        [SerializeField] private string _gamepadBinding = "<Gamepad>/buttonWest";
        [SerializeField] private string _keyboardLabel = "E";
        [SerializeField] private string _gamepadLabel = "X";

        private InputAction _action;
        private bool _usingGamepad;

        public bool InteractPressed => _action != null && _action.IsPressed();

        public string PromptLabel => _usingGamepad ? _gamepadLabel : _keyboardLabel;

        private void OnEnable()
        {
            _action = new InputAction("Interact", InputActionType.Button);
            _action.AddBinding(_keyboardBinding);
            _action.AddBinding(_gamepadBinding);
            _action.performed += OnPerformed;
            _action.Enable();
        }

        private void OnDisable()
        {
            if (_action == null)
            {
                return;
            }

            _action.performed -= OnPerformed;
            _action.Disable();
            _action.Dispose();
            _action = null;
        }

        private void OnPerformed(InputAction.CallbackContext context)
        {
            _usingGamepad = context.control != null && context.control.device is Gamepad;
        }
    }
}
