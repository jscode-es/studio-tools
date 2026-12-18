using System;
using UnityEngine;

namespace Studio.Runtime.Interaction
{
    /// <summary>How the player finds what to use.</summary>
    public enum DetectionMode
    {
        /// <summary>Whatever the origin (usually the camera) is looking at. For first person.</summary>
        Look = 0,

        /// <summary>The best candidate around the player, preferring what they face. For third person, top-down and isometric.</summary>
        Proximity = 1
    }

    /// <summary>
    /// Put this on the player. It looks for an <see cref="Interactable"/>, keeps it as the current target, and uses it
    /// when the button is pressed (or held long enough). It also carries the keys the player has picked up.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/Interaction/Interactor")]
    public class Interactor : MonoBehaviour
    {
        private const int HitBufferSize = 16;
        private const int ColliderBufferSize = 32;

        [SerializeField] private DetectionMode _mode = DetectionMode.Look;
        [SerializeField] private Transform _origin;
        [SerializeField, Min(0.1f)] private float _range = 3f;
        [SerializeField, Min(0f)] private float _aimRadius = 0.1f;
        [SerializeField, Range(10f, 180f)] private float _maxAngle = 100f;
        [SerializeField] private LayerMask _mask = ~0;
        [SerializeField] private QueryTriggerInteraction _triggers = QueryTriggerInteraction.Collide;
        [SerializeField, Min(0.01f)] private float _detectionInterval = 0.05f;
        [SerializeField] private string[] _startingKeys = new string[0];

        [Header("Body and reach")]
        [Tooltip("The height of the player. Heights of interaction points are judged against it.")]
        [SerializeField, Min(0.5f)] private float _bodyHeight = 1.8f;

        [Tooltip("The lowest point, relative to the feet, the player can use. Negative values are below the feet.")]
        [SerializeField] private float _minReachHeight = -0.6f;

        [Tooltip("The highest point, relative to the feet, the player can use.")]
        [SerializeField] private float _maxReachHeight = 2.4f;

        [SerializeField] private HeightThresholds _heightThresholds = HeightThresholds.Default;

        private readonly HoldTracker _hold = new HoldTracker();
        private readonly RaycastHit[] _hits = new RaycastHit[HitBufferSize];
        private readonly Collider[] _colliders = new Collider[ColliderBufferSize];
        private IInteractionInput _input;
        private Interactable _current;
        private float _timer;
        private InteractionContext _context;
        private InteractionPoint _point;
        private Vector3 _anchor;
        private IInteractionGate _gate;

        /// <summary>The keys the player carries.</summary>
        public KeySet Keys { get; } = new KeySet();

        /// <summary>What the player is aiming at, or null.</summary>
        public Interactable Current => _current;

        /// <summary>How far through a held interaction the player is, from 0 to 1.</summary>
        public float HoldProgress => _hold.Progress;

        public DetectionMode Mode
        {
            get => _mode;
            set => _mode = value;
        }

        /// <summary>Where the player is looking from: the origin if set, otherwise this object.</summary>
        public Vector3 OriginPosition => Origin.position;

        /// <summary>The direction the player is facing, from the origin.</summary>
        public Vector3 OriginForward => Origin.forward;

        /// <summary>Where the player stands. Heights of interaction points are measured from here.</summary>
        public Vector3 FeetPosition => transform.position;

        public float BodyHeight => _bodyHeight;

        public HeightThresholds HeightThresholds => _heightThresholds;

        /// <summary>How far the player can reach, in metres.</summary>
        public float Range => _range;

        /// <summary>The lowest height, relative to the feet, the player can use.</summary>
        public float MinReachHeight => _minReachHeight;

        /// <summary>The highest height, relative to the feet, the player can use.</summary>
        public float MaxReachHeight => _maxReachHeight;

        /// <summary>
        /// How the current target looks from where the player stands: how high it is, from which side, how far.
        /// Only meaningful while <see cref="Current"/> is not null.
        /// </summary>
        public InteractionContext CurrentContext => _context;

        /// <summary>The interaction point being used, or null when the current target has no points.</summary>
        public InteractionPoint CurrentPoint => _point;

        /// <summary>The world position the prompt belongs to, before the prompt offset of the interactable.</summary>
        public Vector3 CurrentAnchor => _anchor;

        /// <summary>The label of the button for the prompt, like "E".</summary>
        /// <summary>
        /// Decides when an interaction takes effect, for example a pose that plays first. Null (the default) means at once.
        /// </summary>
        public IInteractionGate Gate
        {
            get => _gate;
            set => _gate = value;
        }

        public string PromptLabel => _input != null ? _input.PromptLabel : "E";

        public event Action<Interactable> Focused;

        public event Action<Interactable> Unfocused;

        public event Action<Interactable> Interacted;

        public event Action<Interactable, string> Denied;

        private Transform Origin => _origin != null ? _origin : transform;

        private bool IsPressed => _input != null && _input.InteractPressed;

        private void Awake()
        {
            FindInput();
            for (var i = 0; i < _startingKeys.Length; i++)
            {
                Keys.Add(_startingKeys[i]);
            }
        }

        private void OnDisable()
        {
            SetCurrent(null);
        }

        private void Update()
        {
            var deltaTime = Time.deltaTime;
            _timer -= deltaTime;

            if (_current != null && !_current.IsAvailable)
            {
                SetCurrent(null);
                _timer = 0f;
            }

            if (_timer <= 0f)
            {
                _timer = _detectionInterval;
                SetCurrent(Detect());
            }

            RefreshContext();

            if (_gate != null && _gate.IsBusy)
            {
                // A pose is playing: a button that is still down must not use the next thing the moment it ends.
                _hold.BlockUntilReleased();
                return;
            }

            if (_current == null)
            {
                _hold.Reset();
                return;
            }

            if (_hold.Update(IsPressed, deltaTime))
            {
                Use(_current);
            }
        }

        /// <summary>Replaces the source of the button. Used when the input does not live on the same object.</summary>
        public void SetInput(IInteractionInput input)
        {
            _input = input;
        }

        /// <summary>Uses a specific interactable now, as if the player had pressed the button on it.</summary>
        public bool Use(Interactable interactable)
        {
            if (interactable == null)
            {
                return false;
            }

            if (_gate != null && interactable.CanInteract(this, out _) && _gate.TryDefer(this, interactable))
            {
                // The gate takes over and calls Complete when the interaction should take effect.
                _timer = 0f;
                return true;
            }

            return Complete(interactable);
        }

        /// <summary>
        /// Makes the interaction take effect now: checks it, runs it and raises <see cref="Interacted"/> or <see cref="Denied"/>.
        /// <see cref="Use"/> calls it, and so does a gate when its pose reaches the right moment.
        /// </summary>
        public bool Complete(Interactable interactable)
        {
            if (interactable == null)
            {
                return false;
            }

            var used = interactable.TryInteract(this, out var reason);
            if (used)
            {
                var handler = Interacted;
                if (handler != null)
                {
                    handler(interactable);
                }
            }
            else
            {
                var handler = Denied;
                if (handler != null)
                {
                    handler(interactable, reason);
                }
            }

            _timer = 0f;
            return used;
        }

        private void RefreshContext()
        {
            if (_current == null)
            {
                _point = null;
                _context = default;
                return;
            }

            if (_current.TryEvaluate(this, 180f, out var evaluation))
            {
                _point = evaluation.Point;
                _context = evaluation.Context;
                _anchor = evaluation.Anchor;
                return;
            }

            // No usable point: describe the object itself, from the middle of its colliders.
            _point = null;
            _anchor = _current.GetFallbackAnchor();
            var centre = _current.TryGetBounds(out var bounds) ? bounds.center : _current.transform.position;
            var facing = Vector3.ProjectOnPlane(FeetPosition - centre, Vector3.up);
            if (facing.sqrMagnitude < 0.0001f)
            {
                facing = _current.transform.forward;
            }

            _context = InteractionGeometry.Evaluate(FeetPosition, centre, facing.normalized, _bodyHeight, _heightThresholds);
        }

        private void FindInput()
        {
            if (_input != null)
            {
                return;
            }

            _input = GetComponentInChildren<IInteractionInput>();
            if (_input == null)
            {
                _input = GetComponentInParent<IInteractionInput>();
            }
        }

        private void SetCurrent(Interactable next)
        {
            if (_current == next)
            {
                return;
            }

            var previous = _current;
            _current = next;

            if (previous != null)
            {
                previous.SetFocused(false);
                var unfocused = Unfocused;
                if (unfocused != null)
                {
                    unfocused(previous);
                }
            }

            _hold.Configure(next != null ? next.HoldDuration : 0f);

            if (next != null)
            {
                if (IsPressed)
                {
                    _hold.BlockUntilReleased();
                }

                next.SetFocused(true);
                var focused = Focused;
                if (focused != null)
                {
                    focused(next);
                }
            }
        }

        private Interactable Detect()
        {
            return _mode == DetectionMode.Look ? DetectLook() : DetectProximity();
        }

        private Interactable DetectLook()
        {
            var origin = Origin;
            var ray = new Ray(origin.position, origin.forward);
            var count = _aimRadius > 0f
                ? Physics.SphereCastNonAlloc(ray, _aimRadius, _hits, _range, _mask, _triggers)
                : Physics.RaycastNonAlloc(ray, _hits, _range, _mask, _triggers);

            var nearest = -1;
            var nearestDistance = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var hit = _hits[i];
                if (hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                if (hit.distance < nearestDistance)
                {
                    nearest = i;
                    nearestDistance = hit.distance;
                }
            }

            if (nearest < 0)
            {
                return null;
            }

            var candidate = _hits[nearest].collider.GetComponentInParent<Interactable>();
            if (candidate == null || !candidate.IsAvailable)
            {
                return null;
            }

            if (candidate.HasPoints)
            {
                return candidate.TryEvaluate(this, 180f, out _) ? candidate : null;
            }

            return nearestDistance > candidate.MaxDistance ? null : candidate;
        }

        private Interactable DetectProximity()
        {
            var origin = Origin;
            var position = origin.position;
            var forward = Vector3.ProjectOnPlane(origin.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = origin.forward;
            }

            var count = Physics.OverlapSphereNonAlloc(position, _range, _colliders, _mask, _triggers);
            Interactable best = null;
            var bestScore = float.NegativeInfinity;

            for (var i = 0; i < count; i++)
            {
                var collider = _colliders[i];
                if (collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                var candidate = collider.GetComponentInParent<Interactable>();
                if (candidate == null || !candidate.IsAvailable)
                {
                    continue;
                }

                float score;
                if (candidate.HasPoints)
                {
                    if (!candidate.TryEvaluate(this, _maxAngle, out var evaluation))
                    {
                        continue;
                    }

                    score = evaluation.Score;
                }
                else
                {
                    var bounds = collider.bounds;
                    var distance = Vector3.Distance(position, bounds.ClosestPoint(position));
                    var toTarget = Vector3.ProjectOnPlane(bounds.center - position, Vector3.up);
                    var angle = toTarget.sqrMagnitude < 0.0001f ? 0f : Vector3.Angle(forward, toTarget);

                    if (!InteractionScoring.TryScore(distance, Mathf.Min(_range, candidate.MaxDistance), angle, _maxAngle, candidate.Priority, out score))
                    {
                        continue;
                    }
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        private void OnDrawGizmosSelected()
        {
            var origin = Origin;
            Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.8f);
            if (_mode == DetectionMode.Look)
            {
                Gizmos.DrawLine(origin.position, origin.position + origin.forward * _range);
            }
            else
            {
                Gizmos.DrawWireSphere(origin.position, _range);
            }

            // The band of heights the player can reach, drawn at the feet.
            var feet = FeetPosition;
            var bottom = feet + Vector3.up * _minReachHeight;
            var top = feet + Vector3.up * _maxReachHeight;
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.6f);
            Gizmos.DrawLine(bottom, top);
            Gizmos.DrawWireCube(bottom, new Vector3(0.3f, 0.01f, 0.3f));
            Gizmos.DrawWireCube(top, new Vector3(0.3f, 0.01f, 0.3f));
        }
    }
}
