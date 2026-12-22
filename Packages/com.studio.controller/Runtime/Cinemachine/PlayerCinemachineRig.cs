#if STUDIO_CINEMACHINE
using Unity.Cinemachine;
using UnityEngine;

namespace Studio.Runtime.Controller
{
    /// <summary>
    /// Lets Cinemachine place the camera of a player. A pivot follows the player at the profile's pivot height and
    /// turns with the angles that <see cref="PlayerCamera"/> reads from the input; a Cinemachine Camera follows that
    /// pivot. The result is the same camera, but with Cinemachine's blending, damping and extensions available.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-40)]
    public sealed class PlayerCinemachineRig : MonoBehaviour
    {
        private const string UntaggedTag = "Untagged";
        private const string PlayerTag = "Player";

        [SerializeField]
        private PlayerController _player;

        [SerializeField]
        private PlayerCamera _playerCamera;

        [SerializeField]
        private Transform _pivot;

        /// <summary>
        /// Creates the rig for a player: the pivot under the player and a Cinemachine Camera set up for the kind of
        /// player. The camera object that holds the <see cref="CinemachineBrain"/> is not touched here. Returns the
        /// object of the Cinemachine Camera so the caller can register it for Undo.
        /// </summary>
        public static GameObject Build(PlayerController player, PlayerCamera playerCamera, ControllerProfile profile)
        {
            var settings = profile.Camera;
            var kind = profile.Kind;

            var pivot = new GameObject("Camera Pivot");
            pivot.transform.SetParent(player.transform, false);
            pivot.transform.localPosition = new Vector3(0f, settings.PivotHeight, 0f);

            var rigObject = new GameObject("Cinemachine Camera");
            var virtualCamera = rigObject.AddComponent<CinemachineCamera>();
            virtualCamera.Follow = pivot.transform;

            var lens = virtualCamera.Lens;
            lens.FieldOfView = settings.FieldOfView;
            if (settings.Orthographic)
            {
                lens.OrthographicSize = settings.OrthographicSize;
                lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
            }

            virtualCamera.Lens = lens;

            if (kind == PlayerKind.FirstPerson)
            {
                rigObject.AddComponent<CinemachineHardLockToTarget>();
            }
            else
            {
                var follow = rigObject.AddComponent<CinemachineThirdPersonFollow>();
                follow.CameraDistance = Mathf.Max(0.1f, settings.Distance);
                follow.ShoulderOffset = kind == PlayerKind.ThirdPerson ? new Vector3(settings.ShoulderOffset, 0f, 0f) : Vector3.zero;
                follow.VerticalArmLength = 0f;
                follow.CameraSide = 1f;

                // Only the third-person camera avoids walls. Top-down, isometric and side-scroller cameras must not
                // be pushed in by roofs and walls, and Cinemachine leaves the avoidance off until it is enabled.
                follow.AvoidObstacles.Enabled = kind == PlayerKind.ThirdPerson;
                follow.AvoidObstacles.CameraRadius = Mathf.Max(0.001f, settings.CollisionRadius);
                IgnorePlayerBody(player, follow);
            }

            rigObject.AddComponent<CinemachineRotateWithFollowTarget>();

            var rig = rigObject.AddComponent<PlayerCinemachineRig>();
            rig._player = player;
            rig._playerCamera = playerCamera;
            rig._pivot = pivot.transform;
            return rigObject;
        }

        private void Awake()
        {
            // Rigs saved before the tag was set would still take the player for an obstacle.
            if (_player != null && TryGetComponent<CinemachineThirdPersonFollow>(out var follow))
            {
                IgnorePlayerBody(_player, follow);
            }
        }

        /// <summary>
        /// Keeps Cinemachine from taking the player's own capsule for an obstacle, which pulls the camera into the
        /// body when the player runs towards it. Cinemachine tells them apart by tag, so a player without one gets
        /// Unity's built-in "Player". A tag that somebody already chose is respected.
        /// </summary>
        private static void IgnorePlayerBody(PlayerController player, CinemachineThirdPersonFollow follow)
        {
            if (!follow.AvoidObstacles.Enabled || !string.IsNullOrEmpty(follow.AvoidObstacles.IgnoreTag))
            {
                return;
            }

            if (player.CompareTag(UntaggedTag))
            {
                player.gameObject.tag = PlayerTag;
            }

            follow.AvoidObstacles.IgnoreTag = player.tag;
        }

        private void LateUpdate()
        {
            if (_player == null || _playerCamera == null || _pivot == null)
            {
                return;
            }

            // The pivot keeps the angles of the look, whatever way the body is facing.
            _pivot.rotation = _playerCamera.LookRotation;
        }
    }
}
#endif
