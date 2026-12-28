using UnityEngine;
using UnityEngine.Rendering;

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
        /// <summary>How much smaller the second sweep is than the first, so it never starts against a wall.</summary>
        private const float SweepMargin = 0.02f;

        /// <summary>Seconds the camera takes to move away again when nothing is in its way any more.</summary>
        private const float ReturnTime = 0.2f;

        /// <summary>Seconds it takes to come closer when something gets in between but there is room where it is.</summary>
        private const float ApproachTime = 0.08f;

        /// <summary>Metres from the body at which the camera is so close that it would only see a piece of it.</summary>
        private const float HideMargin = 0.15f;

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
        private CharacterController _body;
        private float _nearClip;
        private float _reach = 1f;
        private float _distance = float.MaxValue;
        private Vector3 _lastPlace;
        private bool _hasPlace;
        private Renderer[] _hidden;
        private ShadowCastingMode[] _hiddenShadows;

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
            _reach = 1f;
            _distance = float.MaxValue;
            _hasPlace = false;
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
            ShowBody();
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

            ShowBody();

            var offset = CameraMath.OrbitOffset(_pitch, _yaw, settings.Distance);
            transform.SetPositionAndRotation(_pivot + offset, Quaternion.Euler(_pitch, _yaw, 0f));
        }

        /// <summary>
        /// Two sweeps, and the first one starts inside the player, where there is always room. The shoulder can be
        /// inside a wall when the player walks along it, and a sweep that starts there does not see that wall.
        /// </summary>
        private void PlaceThirdPerson(CameraSettings settings)
        {
            var player = _player.transform;
            var body = Body();
            var radius = CameraMath.SweepRadius(settings.CollisionRadius, body != null ? body.radius : settings.CollisionRadius);
            var height = body != null ? CameraMath.SafeHeight(settings.PivotHeight, body.height, radius) : settings.PivotHeight;
            var inside = player.position + Vector3.up * height;

            var shoulder = _pivot + Quaternion.Euler(0f, _yaw, 0f) * Vector3.right * settings.ShoulderOffset;
            var toShoulder = shoulder - inside;
            var length = toShoulder.magnitude;
            if (length > 0.001f)
            {
                var blocked = CameraCollision.TryFindObstacle(inside, radius, toShoulder / length, length, _obstacleLayers, player, out var room);
                _reach = CameraMath.Return(_reach, blocked ? room / length : 1f, ReturnTime, Time.deltaTime);
            }

            var origin = inside + toShoulder * _reach;
            var direction = Quaternion.Euler(_pitch, _yaw, 0f) * Vector3.back;
            radius -= SweepMargin;
            var hit = CameraCollision.TryFindObstacle(origin, radius, direction, settings.Distance, _obstacleLayers, player, out var hitDistance);
            var free = CameraMath.FitDistance(settings.Distance, hit, hitDistance, 0f);
            radius -= SweepMargin;
            _distance = _hasPlace && _distance > free && CanGlide(origin, direction, free, radius, player, out var closer)
                ? closer
                : CameraMath.Return(_distance, free, ReturnTime, Time.deltaTime);

            FitNearClip(radius);
            _lastPlace = origin + direction * _distance;
            _hasPlace = true;
            transform.SetPositionAndRotation(_lastPlace, Quaternion.Euler(_pitch, _yaw, 0f));
            HideBodyWhenClose(body);
        }

        /// <summary>In a narrow place the camera ends up against the player: it keeps its shadow, but not its body.</summary>
        private void HideBodyWhenClose(CharacterController body)
        {
            if (body == null || _player.Visual == null)
            {
                ShowBody();
                return;
            }

            var gap = Mathf.Sqrt(body.bounds.SqrDistance(_lastPlace));
            if (_hidden != null)
            {
                if (gap > HideMargin * 2f)
                {
                    ShowBody();
                }

                return;
            }

            if (gap > HideMargin)
            {
                return;
            }

            _hidden = _player.Visual.GetComponentsInChildren<Renderer>();
            _hiddenShadows = new ShadowCastingMode[_hidden.Length];
            for (var i = 0; i < _hidden.Length; i++)
            {
                _hiddenShadows[i] = _hidden[i].shadowCastingMode;
                _hidden[i].shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
        }

        private void ShowBody()
        {
            if (_hidden == null)
            {
                return;
            }

            for (var i = 0; i < _hidden.Length; i++)
            {
                if (_hidden[i] != null)
                {
                    _hidden[i].shadowCastingMode = _hiddenShadows[i];
                }
            }

            _hidden = null;
        }

        /// <summary>
        /// Something is between the player and the camera. If the camera can move from where it was to a place a bit
        /// closer without touching anything, it is still on this side of the walls and does not need to jump.
        /// </summary>
        private bool CanGlide(Vector3 origin, Vector3 direction, float free, float radius, Transform player, out float closer)
        {
            closer = Mathf.Lerp(_distance, free, 1f - Mathf.Exp(-Time.deltaTime / ApproachTime));
            var move = origin + direction * closer - _lastPlace;
            var length = move.magnitude;
            return length < 0.001f || !CameraCollision.TryFindObstacle(_lastPlace, radius, move / length, length, _obstacleLayers, player, out _);
        }

        /// <summary>The corners of the near plane must stay inside the sphere, or they cut through what it touches.</summary>
        private void FitNearClip(float radius)
        {
            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            if (_nearClip <= 0f)
            {
                _nearClip = _camera.nearClipPlane;
            }

            if (!_camera.orthographic)
            {
                _camera.nearClipPlane = Mathf.Min(_nearClip, CameraMath.MaxNearClip(radius, _camera.fieldOfView, _camera.aspect));
            }
        }

        private CharacterController Body()
        {
            if (_body == null)
            {
                _body = _player.GetComponent<CharacterController>();
            }

            return _body;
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
