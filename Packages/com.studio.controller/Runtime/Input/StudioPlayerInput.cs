using UnityEngine;
using UnityEngine.InputSystem;

namespace Studio.Runtime.Controller
{
    /// <summary>
    /// Default input of the player: keyboard and mouse plus gamepad, read with the Input System. The actions are
    /// built in code, so no Input Actions asset is needed and the bindings are the same in every project.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StudioPlayerInput : MonoBehaviour, IPlayerInput
    {
        [SerializeField]
        [Tooltip("Turn off to ignore the player (cut-scenes, menus).")]
        private bool _inputEnabled = true;

        private InputAction _move;
        private InputAction _lookMouse;
        private InputAction _lookStick;
        private InputAction _jump;
        private InputAction _sprint;
        private InputAction _crouch;
        private bool _built;

        public bool InputEnabled
        {
            get => _inputEnabled;
            set => _inputEnabled = value;
        }

        public PlayerInputState Read()
        {
            Build();
            if (!_inputEnabled)
            {
                return default;
            }

            return new PlayerInputState
            {
                Move = Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f),
                LookDelta = _lookMouse.ReadValue<Vector2>(),
                LookStick = _lookStick.ReadValue<Vector2>(),
                Sprint = _sprint.IsPressed(),
                Crouch = _crouch.IsPressed(),
                JumpHeld = _jump.IsPressed(),
                JumpPressed = _jump.WasPressedThisFrame(),
            };
        }

        private void OnEnable()
        {
            Build();
            _move.Enable();
            _lookMouse.Enable();
            _lookStick.Enable();
            _jump.Enable();
            _sprint.Enable();
            _crouch.Enable();
        }

        private void OnDisable()
        {
            if (!_built)
            {
                return;
            }

            _move.Disable();
            _lookMouse.Disable();
            _lookStick.Disable();
            _jump.Disable();
            _sprint.Disable();
            _crouch.Disable();
        }

        private void OnDestroy()
        {
            if (!_built)
            {
                return;
            }

            _move.Dispose();
            _lookMouse.Dispose();
            _lookStick.Dispose();
            _jump.Dispose();
            _sprint.Dispose();
            _crouch.Dispose();
            _built = false;
        }

        private void Build()
        {
            if (_built)
            {
                return;
            }

            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick", processors: "stickDeadzone");

            _lookMouse = new InputAction("LookMouse", InputActionType.Value, "<Mouse>/delta");

            _lookStick = new InputAction("LookStick", InputActionType.Value);
            _lookStick.AddBinding("<Gamepad>/rightStick", processors: "stickDeadzone");

            _jump = new InputAction("Jump", InputActionType.Button);
            _jump.AddBinding("<Keyboard>/space");
            _jump.AddBinding("<Gamepad>/buttonSouth");

            _sprint = new InputAction("Sprint", InputActionType.Button);
            _sprint.AddBinding("<Keyboard>/leftShift");
            _sprint.AddBinding("<Gamepad>/leftStickPress");

            _crouch = new InputAction("Crouch", InputActionType.Button);
            _crouch.AddBinding("<Keyboard>/leftCtrl");
            _crouch.AddBinding("<Keyboard>/c");
            _crouch.AddBinding("<Gamepad>/buttonEast");

            _built = true;
        }
    }
}
