using System;
using UnityEngine;
using UnityEngine.Events;

namespace Studio.Runtime.Interaction
{
    /// <summary>
    /// Put this on anything the player can use. Choose what it does (door, pickup, lever, conversation or just
    /// events), what it needs (keys, a held button) and how it looks when the player aims at it. The
    /// <see cref="Interactor"/> on the player finds it and calls <see cref="TryInteract"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/Interaction/Interactable")]
    public class Interactable : MonoBehaviour
    {
        [SerializeField] private InteractionKind _kind = InteractionKind.Custom;
        [SerializeField] private string _promptOverride = string.Empty;
        [SerializeField, Min(0f)] private float _holdDuration;
        [SerializeField] private int _priority;
        [SerializeField, Min(0.1f)] private float _maxDistance = 3f;

        [SerializeField] private string[] _requiredKeys = new string[0];
        [SerializeField] private bool _consumeKeys;
        [SerializeField] private string _lockedMessage = string.Empty;
        [SerializeField] private bool _oneShot;

        [SerializeField] private Transform _motionTarget;
        [SerializeField] private MotionStyle _motionStyle = MotionStyle.Rotate;
        [SerializeField] private Vector3 _motionRotation = new Vector3(0f, 90f, 0f);
        [SerializeField] private Vector3 _motionOffset = Vector3.zero;
        [SerializeField, Min(0f)] private float _motionDuration = 0.8f;

        [SerializeField] private string _pickupKey = string.Empty;
        [SerializeField] private bool _destroyOnPickup;

        [Tooltip("Where the prompt sits relative to the interaction point (or the top of the object), in world space.")]
        [SerializeField] private Vector3 _promptOffset = new Vector3(0f, 0.15f, 0f);

        [SerializeField] private bool _highlight = true;
        [SerializeField] private Color _highlightColor = new Color(1f, 0.85f, 0.3f, 1f);
        [SerializeField, Range(0f, 1f)] private float _highlightStrength = 0.5f;

        [SerializeField] private UnityEvent<Interactor> _onInteracted = new UnityEvent<Interactor>();
        [SerializeField] private UnityEvent<string> _onDenied = new UnityEvent<string>();
        [SerializeField] private UnityEvent<bool> _onStateChanged = new UnityEvent<bool>();
        [SerializeField] private UnityEvent<bool> _onFocusChanged = new UnityEvent<bool>();

        private bool _initialised;
        private bool _poseCaptured;
        private Vector3 _closedPosition;
        private Quaternion _closedRotation = Quaternion.identity;
        private float _progress;
        private bool _active;
        private bool _usedUp;
        private bool _focused;
        private RendererTint _tint;
        private InteractionPoint[] _points = new InteractionPoint[0];
        private Collider[] _colliders = new Collider[0];

        public InteractionKind Kind => _kind;

        /// <summary>Where the prompt sits relative to the point it is anchored to.</summary>
        public Vector3 PromptOffset => _promptOffset;

        /// <summary>The interaction points of this object, found among its children. Empty when it has none.</summary>
        public System.Collections.Generic.IReadOnlyList<InteractionPoint> Points
        {
            get
            {
                EnsureInitialised();
                return _points;
            }
        }

        /// <summary>True when at least one interaction point is placed on it. Without points the whole object is the target.</summary>
        public bool HasPoints
        {
            get
            {
                EnsureInitialised();
                return _points.Length > 0;
            }
        }

        public string PromptOverride => _promptOverride;

        public float HoldDuration => _holdDuration;

        public int Priority => _priority;

        public float MaxDistance => _maxDistance;

        public System.Collections.Generic.IReadOnlyList<string> RequiredKeys => _requiredKeys;

        public bool ConsumeKeys => _consumeKeys;

        public string LockedMessage => _lockedMessage;

        public bool OneShot => _oneShot;

        public bool HasExplicitMotionTarget => _motionTarget != null;

        public Transform MotionTarget => _motionTarget != null ? _motionTarget : transform;

        public MotionStyle MotionStyle => _motionStyle;

        public Vector3 MotionRotation => _motionRotation;

        public Vector3 MotionOffset => _motionOffset;

        public float MotionDuration => _motionDuration;

        public string PickupKey => _pickupKey;

        public bool DestroyOnPickup => _destroyOnPickup;

        public bool HighlightEnabled => _highlight;

        public UnityEvent<Interactor> OnInteracted => _onInteracted;

        public UnityEvent<string> OnDenied => _onDenied;

        /// <summary>Raised with the new state when a door or lever opens (true) or closes (false).</summary>
        public UnityEvent<bool> OnStateChanged => _onStateChanged;

        /// <summary>Raised with true when a player starts aiming at it and false when they stop.</summary>
        public UnityEvent<bool> OnFocusChanged => _onFocusChanged;

        /// <summary>True when a door or lever is open or switched on.</summary>
        public bool IsActive => _active;

        /// <summary>True once a pickup has been taken or a one-shot has been used.</summary>
        public bool IsUsedUp => _usedUp;

        public bool IsFocused => _focused;

        /// <summary>True when it can be targeted at all: enabled, in the scene and not used up.</summary>
        public bool IsAvailable => isActiveAndEnabled && !_usedUp;

        /// <summary>How far open a door or lever is, from 0 to 1.</summary>
        public float Progress => _progress;

        private bool Moves => _kind == InteractionKind.Door || _kind == InteractionKind.Lever;

        private void Awake()
        {
            EnsureInitialised();
        }

        private void Update()
        {
            if (Moves)
            {
                Tick(Time.deltaTime);
            }
        }

        private void OnDisable()
        {
            if (_focused)
            {
                _focused = false;
                if (_tint != null)
                {
                    _tint.Clear();
                }
            }
        }

        /// <summary>Whether the player can use it right now. When not, the reason is what to tell them (it can be empty).</summary>
        public bool CanInteract(Interactor interactor, out string reason)
        {
            reason = string.Empty;
            if (!IsAvailable)
            {
                return false;
            }

            var missing = interactor != null ? interactor.Keys.FirstMissing(_requiredKeys) : FirstRequired(_requiredKeys);
            if (!string.IsNullOrEmpty(missing))
            {
                reason = string.IsNullOrWhiteSpace(_lockedMessage) ? "Needs " + missing : _lockedMessage;
                return false;
            }

            return CheckCustomCondition(interactor, out reason);
        }

        /// <summary>Override to add your own rule (a quest step, a time of day...). Return false and say why.</summary>
        protected virtual bool CheckCustomCondition(Interactor interactor, out string reason)
        {
            reason = string.Empty;
            return true;
        }

        /// <summary>The text of the prompt: the action when it can be used, the reason when it cannot.</summary>
        public string GetPrompt(Interactor interactor, out bool canInteract)
        {
            canInteract = CanInteract(interactor, out var reason);
            if (!canInteract)
            {
                return reason;
            }

            return string.IsNullOrWhiteSpace(_promptOverride)
                ? InteractionPrompts.DefaultFor(_kind, _active)
                : _promptOverride;
        }

        /// <summary>Uses it. Returns false, with the reason, when something stops the player.</summary>
        public bool TryInteract(Interactor interactor, out string denialReason)
        {
            EnsureInitialised();
            if (!CanInteract(interactor, out denialReason))
            {
                denialReason = denialReason ?? string.Empty;
                _onDenied.Invoke(denialReason);
                return false;
            }

            denialReason = string.Empty;

            if (_consumeKeys && interactor != null)
            {
                for (var i = 0; i < _requiredKeys.Length; i++)
                {
                    interactor.Keys.Remove(_requiredKeys[i]);
                }
            }

            switch (_kind)
            {
                case InteractionKind.Door:
                case InteractionKind.Lever:
                    ChangeState(!_active, false, true);
                    break;
                case InteractionKind.Pickup:
                    if (interactor != null)
                    {
                        interactor.Keys.Add(_pickupKey);
                    }

                    break;
            }

            _onInteracted.Invoke(interactor);

            if (_kind == InteractionKind.Pickup)
            {
                FinishPickup();
            }
            else if (_oneShot)
            {
                _usedUp = true;
            }

            return true;
        }

        /// <summary>Opens or closes a door or lever from code. With <paramref name="instant"/> it does not animate.</summary>
        public void SetActive(bool active, bool instant = false)
        {
            ChangeState(active, instant, true);
        }

        /// <summary>Puts it back in a saved state without raising events or sounds.</summary>
        public void RestoreState(bool active, bool usedUp)
        {
            ChangeState(active, true, false);
            _usedUp = usedUp;
            if (_kind == InteractionKind.Pickup)
            {
                gameObject.SetActive(!usedUp);
            }
        }

        /// <summary>Advances the door or lever animation. Called every frame; public so tests can drive it.</summary>
        public void Tick(float deltaTime)
        {
            EnsureInitialised();
            var next = DoorMotion.Step(_progress, _active, deltaTime, _motionDuration);
            if (Mathf.Approximately(next, _progress))
            {
                return;
            }

            _progress = next;
            ApplyMotion();
        }

        /// <summary>Called by the <see cref="Interactor"/> when the player starts or stops aiming at it.</summary>
        public void SetFocused(bool focused)
        {
            if (_focused == focused)
            {
                return;
            }

            EnsureInitialised();
            _focused = focused;
            if (_highlight)
            {
                if (focused)
                {
                    _tint.Apply(_highlightColor, _highlightStrength);
                }
                else
                {
                    _tint.Clear();
                }
            }

            _onFocusChanged.Invoke(focused);
        }

        public void SetKind(InteractionKind kind)
        {
            _kind = kind;
        }

        public void ConfigureKeys(string[] requiredKeys, bool consume, string lockedMessage)
        {
            _requiredKeys = requiredKeys ?? new string[0];
            _consumeKeys = consume;
            _lockedMessage = lockedMessage ?? string.Empty;
        }

        public void ConfigureMotion(Transform target, MotionStyle style, Vector3 rotation, Vector3 offset, float duration)
        {
            _motionTarget = target;
            _motionStyle = style;
            _motionRotation = rotation;
            _motionOffset = offset;
            _motionDuration = Mathf.Max(0f, duration);
            CaptureClosedPose();
        }

        public void ConfigurePickup(string key, bool destroy)
        {
            _pickupKey = key ?? string.Empty;
            _destroyOnPickup = destroy;
        }

        /// <summary>Looks for interaction points and colliders again. Call it after adding or removing them at run time.</summary>
        public void RefreshPoints()
        {
            _points = GetComponentsInChildren<InteractionPoint>(true);
            _colliders = GetComponentsInChildren<Collider>(true);
        }

        /// <summary>
        /// Finds the interaction point the player can use best from where they stand, with the context of that approach.
        /// Returns false when there are no points, or none can be used from here (too far, wrong side, out of reach).
        /// </summary>
        public bool TryEvaluate(Interactor interactor, out InteractionEvaluation evaluation)
        {
            return TryEvaluate(interactor, 180f, out evaluation);
        }

        internal bool TryEvaluate(Interactor interactor, float maxAngle, out InteractionEvaluation evaluation)
        {
            EnsureInitialised();
            evaluation = default;
            if (interactor == null || _points.Length == 0)
            {
                return false;
            }

            var origin = interactor.OriginPosition;
            var forward = Vector3.ProjectOnPlane(interactor.OriginForward, Vector3.up);
            var found = false;
            var bestScore = float.NegativeInfinity;
            InteractionPoint bestPoint = null;
            var bestContext = default(InteractionContext);

            for (var i = 0; i < _points.Length; i++)
            {
                var point = _points[i];
                if (point == null || !point.isActiveAndEnabled)
                {
                    continue;
                }

                var context = InteractionGeometry.Evaluate(interactor.FeetPosition, point.Position, point.Forward, interactor.BodyHeight, interactor.HeightThresholds);
                if (!InteractionGeometry.IsApproachAllowed(context.AngleFromFront, point.ApproachAngle))
                {
                    continue;
                }

                var radius = Mathf.Min(point.Radius > 0f ? point.Radius : _maxDistance, interactor.Range);
                var distance = Vector3.Distance(origin, point.Position);
                var toPoint = Vector3.ProjectOnPlane(point.Position - origin, Vector3.up);
                var angle = forward.sqrMagnitude < 0.0001f || toPoint.sqrMagnitude < 0.0001f ? 0f : Vector3.Angle(forward, toPoint);

                if (!InteractionScoring.TryScore(distance, radius, angle, maxAngle, _priority, context.RelativeHeight, interactor.MinReachHeight, interactor.MaxReachHeight, out var score))
                {
                    continue;
                }

                if (score > bestScore)
                {
                    found = true;
                    bestScore = score;
                    bestPoint = point;
                    bestContext = context;
                }
            }

            if (!found)
            {
                return false;
            }

            evaluation = new InteractionEvaluation(bestContext, bestPoint, bestScore, ChooseAnchor(bestPoint));
            return true;
        }

        /// <summary>Where the prompt goes when no point anchors it: above the object. Use <see cref="TryGetBounds"/> for its size.</summary>
        public Vector3 GetFallbackAnchor()
        {
            return TryGetBounds(out var bounds) ? new Vector3(bounds.center.x, bounds.max.y, bounds.center.z) : transform.position;
        }

        /// <summary>The bounds of the enabled colliders of this object. False when it has none.</summary>
        public bool TryGetBounds(out Bounds bounds)
        {
            EnsureInitialised();
            bounds = default;
            var any = false;
            for (var i = 0; i < _colliders.Length; i++)
            {
                var collider = _colliders[i];
                if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (any)
                {
                    bounds.Encapsulate(collider.bounds);
                }
                else
                {
                    bounds = collider.bounds;
                    any = true;
                }
            }

            return any;
        }

        private Vector3 ChooseAnchor(InteractionPoint best)
        {
            if (best != null && best.AnchorsPrompt)
            {
                return best.Position;
            }

            for (var i = 0; i < _points.Length; i++)
            {
                if (_points[i] != null && _points[i].isActiveAndEnabled && _points[i].AnchorsPrompt)
                {
                    return _points[i].Position;
                }
            }

            return GetFallbackAnchor();
        }

        private void EnsureInitialised()
        {
            if (_initialised)
            {
                return;
            }

            _initialised = true;
            if (!_poseCaptured)
            {
                CaptureClosedPose();
            }

            _tint = new RendererTint(GetComponentsInChildren<Renderer>(true));
            RefreshPoints();
        }

        private void CaptureClosedPose()
        {
            var target = MotionTarget;
            _closedPosition = target.localPosition;
            _closedRotation = target.localRotation;
            _poseCaptured = true;
            _progress = _active ? 1f : 0f;
        }

        private void ChangeState(bool active, bool instant, bool notify)
        {
            EnsureInitialised();
            var changed = _active != active;
            _active = active;

            if (instant)
            {
                _progress = active ? 1f : 0f;
                ApplyMotion();
            }

            if (changed && notify)
            {
                _onStateChanged.Invoke(active);
            }
        }

        private void ApplyMotion()
        {
            if (!Moves)
            {
                return;
            }

            var target = MotionTarget;
            var eased = DoorMotion.Ease(_progress);
            if (_motionStyle == MotionStyle.Rotate)
            {
                target.localRotation = _closedRotation * Quaternion.Euler(_motionRotation * eased);
            }
            else
            {
                target.localPosition = _closedPosition + _motionOffset * eased;
            }
        }

        private void FinishPickup()
        {
            _usedUp = true;
            SetFocused(false);
            if (_destroyOnPickup)
            {
                Destroy(gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private static string FirstRequired(string[] keys)
        {
            if (keys == null)
            {
                return string.Empty;
            }

            for (var i = 0; i < keys.Length; i++)
            {
                var name = KeySet.Normalise(keys[i]);
                if (name.Length > 0)
                {
                    return name;
                }
            }

            return string.Empty;
        }
    }
}
