#if STUDIO_CHARACTER_CONTROLLER
using Studio.Runtime.Controller;
using UnityEngine;

namespace Studio.Runtime.Characters
{
    /// <summary>
    /// Feeds an Animator from the player's <see cref="PlayerController"/>: speed, ground, crouch, vertical speed and
    /// the jump. Put it next to the Animator of the model. It finds the controller in a parent, so a character prefab
    /// works as the model of a Character Controller player with no extra setup.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerAnimatorDriver : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash(CharacterAnimatorParameters.Speed);
        private static readonly int GroundedId = Animator.StringToHash(CharacterAnimatorParameters.Grounded);
        private static readonly int CrouchingId = Animator.StringToHash(CharacterAnimatorParameters.Crouching);
        private static readonly int VerticalSpeedId = Animator.StringToHash(CharacterAnimatorParameters.VerticalSpeed);
        private static readonly int JumpId = Animator.StringToHash(CharacterAnimatorParameters.Jump);

        [SerializeField]
        [Tooltip("Seconds the speed parameter takes to follow the real speed, so the blend between walk and run is smooth.")]
        private float _speedDamping = 0.1f;

        private Animator _animator;
        private PlayerController _player;
        private bool _hasSpeed;
        private bool _hasGrounded;
        private bool _hasCrouching;
        private bool _hasVerticalSpeed;
        private bool _hasJump;

        private void OnEnable()
        {
            Resolve();
            if (_player != null)
            {
                _player.Jumped += OnJumped;
            }
        }

        private void OnDisable()
        {
            if (_player != null)
            {
                _player.Jumped -= OnJumped;
            }
        }

        private void Update()
        {
            if (_player == null || _animator == null || _animator.runtimeAnimatorController == null)
            {
                return;
            }

            if (_hasSpeed)
            {
                _animator.SetFloat(SpeedId, _player.NormalizedSpeed, Mathf.Max(0f, _speedDamping), Time.deltaTime);
            }

            if (_hasGrounded)
            {
                _animator.SetBool(GroundedId, _player.IsGrounded);
            }

            if (_hasCrouching)
            {
                _animator.SetBool(CrouchingId, _player.IsCrouching);
            }

            if (_hasVerticalSpeed)
            {
                _animator.SetFloat(VerticalSpeedId, _player.Velocity.y);
            }
        }

        private void OnJumped()
        {
            if (_hasJump && _animator != null)
            {
                _animator.SetTrigger(JumpId);
            }
        }

        private void Resolve()
        {
            _animator = GetComponent<Animator>();
            _player = GetComponentInParent<PlayerController>();

            // The CharacterController moves the body; the clips must not.
            _animator.applyRootMotion = false;

            _hasSpeed = HasParameter(CharacterAnimatorParameters.Speed);
            _hasGrounded = HasParameter(CharacterAnimatorParameters.Grounded);
            _hasCrouching = HasParameter(CharacterAnimatorParameters.Crouching);
            _hasVerticalSpeed = HasParameter(CharacterAnimatorParameters.VerticalSpeed);
            _hasJump = HasParameter(CharacterAnimatorParameters.Jump);
        }

        private bool HasParameter(string parameterName)
        {
            if (_animator == null || _animator.runtimeAnimatorController == null)
            {
                return false;
            }

            foreach (var parameter in _animator.parameters)
            {
                if (parameter.name == parameterName)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
#endif
