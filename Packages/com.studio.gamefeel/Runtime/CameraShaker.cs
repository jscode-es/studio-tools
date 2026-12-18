using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Studio.Runtime.GameFeel
{
    /// <summary>
    /// Shakes the camera. Every hit adds "trauma" (0 to 1) that falls over time; the shake grows with its square, so small
    /// hits are barely felt and big ones throw the camera. The shake is applied only while the camera renders and taken off
    /// right after, so no other script ever sees it: a follow camera, a look script and Cinemachine all keep working with the
    /// real position of the camera.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    [AddComponentMenu("Studio/Game Feel/Camera Shaker")]
    public sealed class CameraShaker : MonoBehaviour
    {
        private static readonly List<CameraShaker> s_active = new List<CameraShaker>();

        [Header("Shake")]
        [Tooltip("The furthest the camera moves at full strength, in metres along each local axis of its parent.")]
        [SerializeField] private Vector3 _maxOffset = new Vector3(0.25f, 0.25f, 0.1f);

        [Tooltip("The furthest the camera turns at full strength, in degrees: pitch, yaw and roll.")]
        [SerializeField] private Vector3 _maxAngle = new Vector3(2f, 2f, 3f);

        [Tooltip("How fast the shake changes, in noise cycles per second. Higher is more nervous.")]
        [SerializeField, Min(0.1f)] private float _frequency = 18f;

        [Header("Trauma")]
        [Tooltip("How much trauma is lost each second. 1 means a full hit lasts a second.")]
        [SerializeField, Min(0.01f)] private float _decay = 1.5f;

        [Tooltip("The shake grows with the trauma to this power. 2 is the usual choice: small hits stay small.")]
        [SerializeField, Range(1f, 4f)] private float _exponent = 2f;

        [Tooltip("Another sequence of noise, so two cameras do not shake the same way.")]
        [SerializeField] private int _seed;

        private Camera _camera;
        private float _trauma;
        private float _time;
        private bool _applied;
        private Vector3 _savedPosition;
        private Quaternion _savedRotation;

        /// <summary>Every camera shaker that is enabled. <see cref="GameFeel.Shake"/> adds trauma to all of them.</summary>
        public static IReadOnlyList<CameraShaker> Active => s_active;

        public float Trauma => _trauma;

        public bool IsShaking => _trauma > 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_active.Clear();
        }

        public void AddTrauma(float amount)
        {
            _trauma = ShakeMath.AddTrauma(_trauma, amount);
        }

        public void Clear()
        {
            _trauma = 0f;
        }

        public void Configure(Vector3 maxOffset, Vector3 maxAngle, float frequency, float decay)
        {
            _maxOffset = maxOffset;
            _maxAngle = maxAngle;
            _frequency = Mathf.Max(0.1f, frequency);
            _decay = Mathf.Max(0.01f, decay);
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        private void OnEnable()
        {
            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            s_active.Add(this);

            // The built-in pipeline raises the Camera callbacks and a scriptable one raises the manager's events; only one
            // of the two families ever fires, so listening to both is safe.
            Camera.onPreCull += OnCameraBegin;
            Camera.onPostRender += OnCameraEnd;
            RenderPipelineManager.beginCameraRendering += OnPipelineBegin;
            RenderPipelineManager.endCameraRendering += OnPipelineEnd;
        }

        private void OnDisable()
        {
            Camera.onPreCull -= OnCameraBegin;
            Camera.onPostRender -= OnCameraEnd;
            RenderPipelineManager.beginCameraRendering -= OnPipelineBegin;
            RenderPipelineManager.endCameraRendering -= OnPipelineEnd;
            s_active.Remove(this);

            Restore();
            _trauma = 0f;
        }

        private void Update()
        {
            // Real time, so the camera keeps shaking during a hit-stop, which is exactly when it should.
            var delta = Time.unscaledDeltaTime;
            _time += delta;
            _trauma = ShakeMath.Decay(_trauma, _decay, delta);
        }

        private void OnCameraBegin(Camera camera)
        {
            if (camera == _camera)
            {
                Apply();
            }
        }

        private void OnCameraEnd(Camera camera)
        {
            if (camera == _camera)
            {
                Restore();
            }
        }

        private void OnPipelineBegin(ScriptableRenderContext context, Camera camera)
        {
            if (camera == _camera)
            {
                Apply();
            }
        }

        private void OnPipelineEnd(ScriptableRenderContext context, Camera camera)
        {
            if (camera == _camera)
            {
                Restore();
            }
        }

        private void Apply()
        {
            if (_applied || _trauma <= 0f)
            {
                return;
            }

            var sample = ShakeMath.Evaluate(_trauma, _exponent, _time, _frequency, _maxOffset, _maxAngle, _seed);
            _savedPosition = transform.localPosition;
            _savedRotation = transform.localRotation;
            transform.localPosition = _savedPosition + sample.Position;
            transform.localRotation = _savedRotation * Quaternion.Euler(sample.EulerAngles);
            _applied = true;
        }

        private void Restore()
        {
            if (!_applied)
            {
                return;
            }

            transform.localPosition = _savedPosition;
            transform.localRotation = _savedRotation;
            _applied = false;
        }
    }
}
