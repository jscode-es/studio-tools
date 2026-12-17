using UnityEngine;

namespace Studio.Runtime.Controller
{
    /// <summary>
    /// The movement rules of the player (acceleration, jump, coyote time, slopes, crouch) with no Unity objects,
    /// so they run the same in a test as in the game. <see cref="PlayerController"/> feeds it the input and the
    /// ground and applies the velocity it returns.
    /// </summary>
    public sealed class MotorSimulator
    {
        private const float MinLandingSpeed = 3f;
        private const float GroundedMaxRise = 0.1f;

        private MovementSettings _settings;
        private float _jumpBuffer;
        private float _timeSinceGrounded;
        private int _airJumpsUsed;
        private bool _jumpCutDone;

        public MotorSimulator(MovementSettings settings)
        {
            Configure(settings);
        }

        /// <summary>Horizontal velocity in world space.</summary>
        public Vector3 Horizontal { get; private set; }

        /// <summary>Vertical velocity. Positive goes up.</summary>
        public float Vertical { get; private set; }

        public bool Grounded { get; private set; }

        public bool Crouching { get; private set; }

        public bool Sliding { get; private set; }

        /// <summary>True from the moment of a jump until the player lands again.</summary>
        public bool Jumping { get; private set; }

        public void Configure(MovementSettings settings)
        {
            _settings = (settings ?? new MovementSettings()).Clamped();
        }

        /// <summary>Stops all movement and forgets any jump in progress.</summary>
        public void Reset()
        {
            Horizontal = Vector3.zero;
            Vertical = 0f;
            Grounded = false;
            Crouching = false;
            Sliding = false;
            Jumping = false;
            _jumpBuffer = 0f;
            _timeSinceGrounded = 0f;
            _airJumpsUsed = 0;
            _jumpCutDone = false;
        }

        public MotorResult Step(MotorInput input, GroundInfo ground, float deltaTime)
        {
            var s = _settings;
            var dt = Mathf.Max(0f, deltaTime);
            var result = new MotorResult();

            // Ground: a player that is still going up has not landed yet, whatever the probe says.
            var grounded = ground.Grounded && Vertical <= GroundedMaxRise;
            var normal = ground.Normal.sqrMagnitude > 0.5f ? ground.Normal.normalized : Vector3.up;
            var slopeAngle = grounded ? Vector3.Angle(normal, Vector3.up) : 0f;
            var sliding = grounded && slopeAngle > s.MaxSlopeAngle;

            var landingSpeed = Mathf.Max(MinLandingSpeed, s.GroundStickSpeed + 1f);
            if (grounded && !Grounded && -Vertical > landingSpeed)
            {
                result.Landed = true;
            }

            if (grounded)
            {
                _timeSinceGrounded = 0f;
                _airJumpsUsed = 0;
                Jumping = false;
                _jumpCutDone = false;
            }
            else
            {
                _timeSinceGrounded += dt;
            }

            // Crouch: standing up needs room above the head.
            var wantsCrouch = s.CanCrouch && input.Crouch;
            Crouching = wantsCrouch || (Crouching && !input.CanStand);
            if (!s.CanCrouch && input.CanStand)
            {
                Crouching = false;
            }

            // Horizontal speed.
            var wish = input.DesiredDirection;
            wish.y = 0f;
            wish = Vector3.ClampMagnitude(wish, 1f);
            var hasInput = wish.sqrMagnitude > 0.0001f;

            var speed = s.WalkSpeed;
            if (Crouching)
            {
                speed = s.CrouchSpeed;
            }
            else if (input.Sprint && s.CanRun)
            {
                speed = s.RunSpeed;
            }

            var horizontal = Horizontal;
            if (sliding)
            {
                var downhill = Vector3.ProjectOnPlane(Vector3.down, normal);
                downhill.y = 0f;
                if (downhill.sqrMagnitude > 0.0001f)
                {
                    horizontal += downhill.normalized * (s.SlideAcceleration * dt);
                }

                horizontal = Vector3.ClampMagnitude(horizontal, Mathf.Max(0.01f, s.SlideMaxSpeed));
            }
            else
            {
                var rate = hasInput ? s.Acceleration : s.Deceleration;
                if (!grounded)
                {
                    rate *= s.AirControl;
                }

                horizontal = Vector3.MoveTowards(horizontal, wish * speed, rate * dt);
            }

            Horizontal = horizontal;
            Sliding = sliding;

            // Jump.
            if (input.JumpPressed)
            {
                _jumpBuffer = s.JumpBufferTime;
            }
            else
            {
                _jumpBuffer = Mathf.Max(0f, _jumpBuffer - dt);
            }

            var canGroundJump = !Jumping && _timeSinceGrounded <= s.CoyoteTime && !Crouching && !sliding;
            var canAirJump = !canGroundJump && !grounded && _airJumpsUsed < s.MaxAirJumps;
            var jumped = false;

            if (_jumpBuffer > 0f && s.JumpHeight > 0f && (canGroundJump || canAirJump))
            {
                Vertical = Mathf.Sqrt(2f * s.JumpHeight * s.Gravity);
                if (!canGroundJump)
                {
                    _airJumpsUsed++;
                }

                Jumping = true;
                _jumpCutDone = false;
                _jumpBuffer = 0f;
                _timeSinceGrounded = s.CoyoteTime + 1f;
                grounded = false;
                jumped = true;
            }
            else if (Jumping && !_jumpCutDone && Vertical > 0f && !input.JumpHeld)
            {
                Vertical *= s.JumpCutMultiplier;
                _jumpCutDone = true;
            }

            // Gravity.
            if (grounded)
            {
                Vertical = -s.GroundStickSpeed;
            }
            else
            {
                var gravity = s.Gravity * (Vertical < 0f ? s.FallGravityMultiplier : 1f);
                Vertical = Mathf.Max(-s.MaxFallSpeed, Vertical - gravity * dt);
            }

            Grounded = grounded;
            result.Jumped = jumped;
            result.Velocity = BuildVelocity(horizontal, grounded, sliding, normal);
            return result;
        }

        private Vector3 BuildVelocity(Vector3 horizontal, bool grounded, bool sliding, Vector3 normal)
        {
            var planar = horizontal;
            if (grounded && !sliding)
            {
                // Follow the slope instead of bouncing along it.
                var projected = Vector3.ProjectOnPlane(horizontal, normal);
                if (projected.sqrMagnitude > 0.000001f)
                {
                    planar = projected.normalized * horizontal.magnitude;
                }
            }

            return planar + Vector3.up * Vertical;
        }
    }
}
