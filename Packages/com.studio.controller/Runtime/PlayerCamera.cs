using UnityEngine;

namespace Studio.Runtime.Controller
{
    /// <summary>
    /// The camera of a player. It looks, follows and avoids walls according to the player's <see cref="PlayerKind"/>:
    /// the eyes in first person, an orbit with collision in third person and a fixed angle for top-down, isometric
    /// and side-scroller. Put it on the camera object, not under the player.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(Camera))]
    public sealed class PlayerCamera : MonoBehaviour
    {
        private const float MinOrbitDistance = 0.3f;

        [SerializeField]
        private PlayerController _player;

        [SerializeField]
        private ControllerProfile _profile;

        [SerializeField]
        [Tooltip("What the third-person camera must not go through.")]
        private LayerMask _obstacleLayers = ~0;

        [SerializeField]
        [Tooltip("Hides the cursor and keeps it in the window while playing (first and third person).")]
        private bool _lockCursor = true;

        [SerializeField]
        [Tooltip("Off when Cinemachine places the camera: this component then only handles the look input and keeps the angles.")]
        private bool _drivesCamera = true;

        private Camera _camera;
        private float _yaw;
        private float _pitch;
        private Vector3 _pivot;
        private bool _hasPivot;
        private bool _started;

        public float Yaw => _yaw;

        public float Pitch => _pitch;

        /// <summary>The rotation the camera looks with, from the current yaw and pitch.</summary>
        public Quaternion LookRotation => Quaternion.Euler(_pitch, _yaw, 0f);

        /// <summary>Whether this component places the camera. False when Cinemachine does.</summary>
        public bool DrivesCamera => _drivesCamera;

        private CameraSettings Settings => ActiveProfile().Camera;

        private PlayerKind Kind => ActiveProfile().Kind;

        /// <summary>Gives the camera its player and settings. Used by the editor tools that create a player.</summary>
        public void Configure(PlayerController player, ControllerProfile profile)
        {
            _player = player;
            _profile = profile;
        }

        /// <summary>Hands the placing of the camera to another system (Cinemachine) or takes it back.</summary>
        public void SetDrivesCamera(bool drives)
        {
            _drivesCamera = drives;
            if (drives && _started)
            {
                ApplyLens(Settings);
            }
        }

        /// <summary>Turns the camera around the player. Used when the player stands on something that rotates.</summary>
        public void AddYaw(float degrees)
        {
            _yaw += degrees;
        }

        /// <summary>Starts again behind the player, as if the level had just begun.</summary>
        public void Snap()
        {
            _started = false;
            _hasPivot = false;
        }

        private void OnEnable()
        {
            if (_lockCursor && Application.isPlaying && IsFreeLook(Kind))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void OnDisable()
        {
            if (_lockCursor && Application.isPlaying)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void Update()
        {
            EnsureStarted();
            if (!IsFreeLook(Kind) || _player == null)
            {
                return;
            }

            var input = _player.ReadInput();
            CameraMath.ApplyLook(ref _yaw, ref _pitch, input.LookDelta, input.LookStick, Settings, Time.deltaTime);
        }

        private void LateUpdate()
        {
            EnsureStarted();
            if (_player == null || !_drivesCamera)
            {
                return;
            }

            var settings = Settings;
            var kind = Kind;
            var target = _player.transform.position + Vector3.up * settings.PivotHeight;

            if (kind == PlayerKind.FirstPerson)
            {
                _pivot = target;
                _hasPivot = true;
                transform.SetPositionAndRotation(target, Quaternion.Euler(_pitch, _yaw, 0f));
                return;
            }

            _pivot = _hasPivot ? CameraMath.Damp(_pivot, target, settings.FollowSmoothing, Time.deltaTime) : target;
            _hasPivot = true;

            if (kind == PlayerKind.ThirdPerson)
            {
                PlaceThirdPerson(settings);
                return;
            }

            var offset = CameraMath.OrbitOffset(_pitch, _yaw, settings.Distance);
            transform.SetPositionAndRotation(_pivot + offset, Quaternion.Euler(_pitch, _yaw, 0f));
        }

        private void PlaceThirdPerson(CameraSettings settings)
        {
            var side = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right * settings.ShoulderOffset;
            var origin = _pivot + side;
            var direction = Quaternion.Euler(_pitch, _yaw, 0f) * Vector3.back;

            var hit = Physics.SphereCast(
                origin,
                Mathf.Max(0.01f, settings.CollisionRadius),
                direction,
                out var info,
                settings.Distance,
                _obstacleLayers,
                QueryTriggerInteraction.Ignore);

            var distance = CameraMath.FitDistance(settings.Distance, hit, hit ? info.distance : 0f, MinOrbitDistance);
            transform.SetPositionAndRotation(origin + direction * distance, Quaternion.Euler(_pitch, _yaw, 0f));
        }

        private void EnsureStarted()
        {
            if (_started)
            {
                return;
            }

            _started = true;
            var settings = Settings;
            var kind = Kind;

            _pitch = settings.Pitch;
            _yaw = IsFreeLook(kind) && _player != null ? _player.transform.eulerAngles.y : settings.Yaw;

            if (_drivesCamera)
            {
                ApplyLens(settings);
            }
        }

        private void ApplyLens(CameraSettings settings)
        {
            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            _camera.fieldOfView = settings.FieldOfView;
            _camera.orthographic = settings.Orthographic;
            if (settings.Orthographic)
            {
                _camera.orthographicSize = settings.OrthographicSize;
            }
        }

        private ControllerProfile ActiveProfile()
        {
            if (_player != null && _player.Profile != null)
            {
                return _player.Profile;
            }

            if (_profile != null)
            {
                return _profile;
            }

            if (_fallback == null)
            {
                _fallback = ControllerProfile.CreateDefault(PlayerKind.ThirdPerson);
                _fallback.hideFlags = HideFlags.DontSave;
            }

            return _fallback;
        }

        private ControllerProfile _fallback;

        private static bool IsFreeLook(PlayerKind kind)
        {
            return kind == PlayerKind.FirstPerson || kind == PlayerKind.ThirdPerson;
        }

        private void OnDestroy()
        {
            if (_fallback != null)
            {
                Destroy(_fallback);
            }
        }
    }
}
