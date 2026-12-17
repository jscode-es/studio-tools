using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Controller
{
    /// <summary>
    /// Everything that defines how a kind of player feels: the movement, the capsule and the camera. A profile is an
    /// asset, so the team shares it and a game can have several (a walking player, a boat...).
    /// </summary>
    [CreateAssetMenu(fileName = "ControllerProfile", menuName = "Studio/Controller/Controller Profile")]
    public sealed class ControllerProfile : ScriptableObject
    {
        [SerializeField]
        private PlayerKind _kind = PlayerKind.ThirdPerson;

        [SerializeField]
        private MovementSettings _movement = new MovementSettings();

        [SerializeField]
        private CapsuleSettings _capsule = new CapsuleSettings();

        [SerializeField]
        private CameraSettings _camera = CameraSettings.ForKind(PlayerKind.ThirdPerson);

        public PlayerKind Kind => _kind;

        public MovementSettings Movement => _movement;

        public CapsuleSettings Capsule => _capsule;

        public CameraSettings Camera => _camera;

        /// <summary>A new profile with the recommended values for a kind. The caller owns the instance.</summary>
        public static ControllerProfile CreateDefault(PlayerKind kind)
        {
            var profile = CreateInstance<ControllerProfile>();
            profile.ResetToDefaults(kind);
            return profile;
        }

        /// <summary>Puts the recommended values of a kind into this profile.</summary>
        public void ResetToDefaults(PlayerKind kind)
        {
            _kind = kind;
            _movement = new MovementSettings();
            _capsule = new CapsuleSettings();
            _camera = CameraSettings.ForKind(kind);

            if (kind == PlayerKind.SideScroller)
            {
                _movement.AirControl = 0.7f;
                _movement.MaxAirJumps = 0;
            }
            else if (kind == PlayerKind.TopDown || kind == PlayerKind.Isometric)
            {
                _movement.CanCrouch = false;
            }
        }

        /// <summary>Settings that are probably a mistake. Empty when everything looks fine.</summary>
        public List<string> FindProblems()
        {
            var problems = new List<string>();
            if (_movement.RunSpeed < _movement.WalkSpeed)
            {
                problems.Add("The run speed is lower than the walk speed.");
            }

            if (_movement.CrouchSpeed > _movement.WalkSpeed)
            {
                problems.Add("The crouch speed is higher than the walk speed.");
            }

            if (_movement.JumpHeight > 0f && _movement.Gravity < 1f)
            {
                problems.Add("Gravity is almost zero, so a jump would last forever.");
            }

            if (_movement.MaxSlopeAngle > 60f)
            {
                problems.Add("Walking on slopes steeper than 60 degrees looks like climbing.");
            }

            if (_capsule.StepHeight > _capsule.Height * 0.5f)
            {
                problems.Add("The step height is more than half the player's height.");
            }

            if (_capsule.CrouchHeight >= _capsule.Height && _movement.CanCrouch)
            {
                problems.Add("The crouch height is not lower than the standing height.");
            }

            if (_kind != PlayerKind.FirstPerson && _camera.Distance < 0.5f)
            {
                problems.Add("The camera distance is too small for this kind of player.");
            }

            if (_camera.Orthographic && _kind == PlayerKind.FirstPerson)
            {
                problems.Add("A first-person camera should not be orthographic.");
            }

            return problems;
        }
    }
}
