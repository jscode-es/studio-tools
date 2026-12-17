using System;
using UnityEngine;

namespace Studio.Runtime.Controller
{
    /// <summary>
    /// Moves the player. It reads the input, asks the <see cref="MotorSimulator"/> for a velocity and applies it with a
    /// Unity <see cref="CharacterController"/>, adding what only the scene knows: the ground below, the room above the
    /// head and the platform the player stands on. The look of the movement is set by a <see cref="ControllerProfile"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        private const float GroundProbeStart = 0.05f;

        [SerializeField]
        private ControllerProfile _profile;

        [SerializeField]
        private PlayerCamera _playerCamera;

        [SerializeField]
        [Tooltip("What counts as ground and as a ceiling.")]
        private LayerMask _groundLayers = ~0;

        [SerializeField]
        [Tooltip("Optional model that is shown or hidden as a whole (for example the body in first person).")]
        private Transform _visual;

        private CharacterController _body;
        private MotorSimulator _motor;
        private ControllerProfile _active;
        private ControllerProfile _runtimeProfile;
        private CapsuleSettings _capsule = new CapsuleSettings();
        private MonoBehaviour _inputBehaviour;
        private IPlayerInput _customInput;

        private Transform _platform;
        private Vector3 _platformLocalPoint;
        private Vector3 _platformWorldPoint;
        private float _platformYaw;

        public event Action Jumped;

        public event Action Landed;

        public ControllerProfile Profile => _active;

        /// <summary>The camera that follows this player, if it has one.</summary>
        public PlayerCamera PlayerCamera => _playerCamera;

        /// <summary>The optional model of the player, if one was given.</summary>
        public Transform Visual => _visual;

        public PlayerKind Kind => _active != null ? _active.Kind : PlayerKind.ThirdPerson;

        public bool IsGrounded => _motor != null && _motor.Grounded;

        public bool IsCrouching => _motor != null && _motor.Crouching;

        public bool IsSliding => _motor != null && _motor.Sliding;

        /// <summary>The velocity applied in the last frame, in world space.</summary>
        public Vector3 Velocity { get; private set; }

        /// <summary>Horizontal speed in metres per second.</summary>
        public float PlanarSpeed => new Vector3(Velocity.x, 0f, Velocity.z).magnitude;

        /// <summary>Speed divided by the run speed, from 0 to 1 and above when something pushes the player. Handy for animation blends.</summary>
        public float NormalizedSpeed
        {
            get
            {
                var run = _active != null ? Mathf.Max(0.01f, _active.Movement.RunSpeed) : 1f;
                return PlanarSpeed / run;
            }
        }

        /// <summary>Gives the controller its settings. Used by the editor tools that create a player.</summary>
        public void Configure(ControllerProfile profile, PlayerCamera playerCamera, Transform visual)
        {
            _profile = profile;
            _playerCamera = playerCamera;
            _visual = visual;
        }

        /// <summary>Replaces the input source, for example with an AI or a replay. Pass null to go back to the default.</summary>
        public void SetInput(IPlayerInput input)
        {
            _customInput = input;
        }

        /// <summary>Changes the profile while playing.</summary>
        public void SetProfile(ControllerProfile profile)
        {
            _profile = profile;
            ApplyProfile();
        }

        /// <summary>This frame's input. Safe to call more than once per frame.</summary>
        public PlayerInputState ReadInput()
        {
            if (_customInput != null)
            {
                return _customInput.Read();
            }

            if (_inputBehaviour != null)
            {
                var source = _inputBehaviour as IPlayerInput;
                if (source != null)
                {
                    return source.Read();
                }
            }

            return default;
        }

        /// <summary>Puts the player somewhere else without moving through the world.</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            EnsureReady();
            _body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _body.enabled = true;
            _motor.Reset();
            _platform = null;
            Velocity = Vector3.zero;
        }

        private void Awake()
        {
            EnsureReady();
        }

        private void OnDestroy()
        {
            if (_runtimeProfile != null)
            {
                Destroy(_runtimeProfile);
            }
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            EnsureReady();
            var kind = Kind;
            var settings = _active.Movement;
            var input = ReadInput();

            FollowPlatform(kind);

            var referenceYaw = ReferenceYaw();
            var direction = PlayerMath.DesiredDirection(kind, input.Move, referenceYaw);
            var ground = ProbeGround(out var groundCollider);

            var motorInput = new MotorInput
            {
                DesiredDirection = direction,
                Sprint = input.Sprint,
                Crouch = input.Crouch,
                JumpHeld = input.JumpHeld,
                JumpPressed = input.JumpPressed,
                CanStand = CanStand(),
            };

            var result = _motor.Step(motorInput, ground, dt);
            var velocity = result.Velocity;

            if (kind == PlayerKind.SideScroller)
            {
                // The world has no depth for this player: never move along the camera's axis.
                var depth = Quaternion.Euler(0f, referenceYaw, 0f) * Vector3.forward;
                velocity -= depth * Vector3.Dot(velocity, depth);
            }

            UpdateCapsuleHeight(dt);
            UpdateFacing(kind, direction, settings, dt);

            _body.Move(velocity * dt);
            Velocity = velocity;
            TrackPlatform(ground.Grounded ? groundCollider : null);

            if (result.Jumped)
            {
                Jumped?.Invoke();
            }

            if (result.Landed)
            {
                Landed?.Invoke();
            }
        }

        private void EnsureReady()
        {
            if (_body == null)
            {
                _body = GetComponent<CharacterController>();
            }

            if (_inputBehaviour == null)
            {
                _inputBehaviour = GetComponent<IPlayerInput>() as MonoBehaviour;
            }

            if (_active == null)
            {
                ApplyProfile();
            }
        }

        private void ApplyProfile()
        {
            if (_body == null)
            {
                _body = GetComponent<CharacterController>();
            }

            if (_profile != null)
            {
                _active = _profile;
            }
            else
            {
                if (_runtimeProfile == null)
                {
                    _runtimeProfile = ControllerProfile.CreateDefault(PlayerKind.ThirdPerson);
                    _runtimeProfile.hideFlags = HideFlags.DontSave;
                }

                _active = _runtimeProfile;
            }

            _capsule = _active.Capsule.Clamped();
            if (_motor == null)
            {
                _motor = new MotorSimulator(_active.Movement);
            }
            else
            {
                _motor.Configure(_active.Movement);
            }

            _body.radius = _capsule.Radius;
            _body.height = _capsule.Height;
            _body.center = new Vector3(0f, _capsule.Height * 0.5f, 0f);
            _body.stepOffset = _capsule.StepHeight;
            _body.skinWidth = _capsule.SkinWidth;
            _body.slopeLimit = Mathf.Clamp(_active.Movement.MaxSlopeAngle, 0f, 89f);
            _body.minMoveDistance = 0f;
        }

        private float ReferenceYaw()
        {
            if (_playerCamera != null)
            {
                return _playerCamera.Yaw;
            }

            var main = Camera.main;
            return main != null ? main.transform.eulerAngles.y : transform.eulerAngles.y;
        }

        private GroundInfo ProbeGround(out Collider groundCollider)
        {
            groundCollider = null;
            var radius = _body.radius;
            var origin = transform.position + Vector3.up * (radius + GroundProbeStart);
            var distance = GroundProbeStart + _capsule.GroundProbeDistance + _body.skinWidth;

            if (Physics.SphereCast(origin, radius * 0.9f, Vector3.down, out var hit, distance, _groundLayers, QueryTriggerInteraction.Ignore))
            {
                groundCollider = hit.collider;
                return new GroundInfo(true, hit.normal);
            }

            if (_body.isGrounded)
            {
                return GroundInfo.Flat;
            }

            return GroundInfo.InAir;
        }

        private bool CanStand()
        {
            var current = _body.height;
            if (current >= _capsule.Height - 0.01f)
            {
                return true;
            }

            var radius = _body.radius;
            var origin = transform.position + Vector3.up * (current - radius);
            var distance = _capsule.Height - current + _body.skinWidth;
            return !Physics.SphereCast(origin, radius * 0.95f, Vector3.up, out _, distance, _groundLayers, QueryTriggerInteraction.Ignore);
        }

        private void UpdateCapsuleHeight(float deltaTime)
        {
            var target = _motor.Crouching ? _capsule.CrouchHeight : _capsule.Height;
            var height = Mathf.MoveTowards(_body.height, target, _capsule.CrouchTransitionSpeed * deltaTime);
            if (Mathf.Approximately(height, _body.height))
            {
                return;
            }

            _body.height = height;
            _body.center = new Vector3(0f, height * 0.5f, 0f);
        }

        private void UpdateFacing(PlayerKind kind, Vector3 direction, MovementSettings settings, float deltaTime)
        {
            if (!PlayerMath.FacesMovement(kind))
            {
                transform.rotation = Quaternion.Euler(0f, ReferenceYaw(), 0f);
                return;
            }

            var yaw = PlayerMath.RotateTowards(transform.eulerAngles.y, direction, settings.TurnSpeed, deltaTime);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private void FollowPlatform(PlayerKind kind)
        {
            if (_platform == null)
            {
                return;
            }

            var world = _platform.TransformPoint(_platformLocalPoint);
            var delta = world - _platformWorldPoint;
            if (delta.sqrMagnitude > 0.000001f)
            {
                _body.Move(delta);
            }

            if (kind == PlayerKind.FirstPerson || kind == PlayerKind.ThirdPerson)
            {
                var yawDelta = Mathf.DeltaAngle(_platformYaw, _platform.eulerAngles.y);
                if (Mathf.Abs(yawDelta) > 0.001f)
                {
                    transform.Rotate(0f, yawDelta, 0f, Space.World);
                    if (_playerCamera != null)
                    {
                        _playerCamera.AddYaw(yawDelta);
                    }
                }
            }
        }

        private void TrackPlatform(Collider ground)
        {
            if (ground == null)
            {
                _platform = null;
                return;
            }

            _platform = ground.transform;
            _platformWorldPoint = transform.position;
            _platformLocalPoint = _platform.InverseTransformPoint(_platformWorldPoint);
            _platformYaw = _platform.eulerAngles.y;
        }

        private void OnValidate()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            ApplyProfile();
        }
    }
}
