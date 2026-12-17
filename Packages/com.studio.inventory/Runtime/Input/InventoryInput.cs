using UnityEngine;
using UnityEngine.InputSystem;

namespace Studio.Runtime.Items
{
    /// <summary>
    /// Opens and closes the <see cref="InventoryView"/> (Tab, I or the gamepad's select button), moves the selection
    /// (arrows or d-pad) and equips (Enter or the gamepad's south button). The actions are built in code. Put it on
    /// the same object as the view.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(InventoryView))]
    [AddComponentMenu("Studio/Inventory/Inventory Input")]
    public sealed class InventoryInput : MonoBehaviour
    {
        private InventoryView _view;
        private InputAction _toggle;
        private InputAction _navigate;
        private InputAction _submit;
        private Vector2 _lastNavigate;

        private void OnEnable()
        {
            _view = GetComponent<InventoryView>();

            _toggle = new InputAction("Toggle Inventory", InputActionType.Button);
            _toggle.AddBinding("<Keyboard>/tab");
            _toggle.AddBinding("<Keyboard>/i");
            _toggle.AddBinding("<Gamepad>/select");
            _toggle.performed += OnToggle;

            _navigate = new InputAction("Navigate Inventory", InputActionType.Value);
            _navigate.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            _navigate.AddBinding("<Gamepad>/dpad");
            _navigate.performed += OnNavigate;

            _submit = new InputAction("Submit Inventory", InputActionType.Button);
            _submit.AddBinding("<Keyboard>/enter");
            _submit.AddBinding("<Gamepad>/buttonSouth");
            _submit.performed += OnSubmit;

            _toggle.Enable();
            _navigate.Enable();
            _submit.Enable();
        }

        private void OnDisable()
        {
            Dispose(ref _toggle, OnToggle);
            Dispose(ref _navigate, OnNavigate);
            Dispose(ref _submit, OnSubmit);
        }

        private static void Dispose(ref InputAction action, System.Action<InputAction.CallbackContext> handler)
        {
            if (action == null)
            {
                return;
            }

            action.performed -= handler;
            action.Disable();
            action.Dispose();
            action = null;
        }

        private void OnToggle(InputAction.CallbackContext context)
        {
            _view.Toggle();
        }

        private void OnNavigate(InputAction.CallbackContext context)
        {
            var value = context.ReadValue<Vector2>();
            var wasIdle = _lastNavigate.sqrMagnitude < 0.25f;
            _lastNavigate = value;
            if (!wasIdle || value.sqrMagnitude < 0.25f)
            {
                return;
            }

            var step = Mathf.Abs(value.x) >= Mathf.Abs(value.y)
                ? new Vector2Int(value.x > 0f ? 1 : -1, 0)
                : new Vector2Int(0, value.y > 0f ? -1 : 1);
            _view.Navigate(step);
        }

        private void OnSubmit(InputAction.CallbackContext context)
        {
            _view.Submit();
        }
    }
}
