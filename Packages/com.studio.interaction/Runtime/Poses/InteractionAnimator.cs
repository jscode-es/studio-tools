using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Interaction
{
    /// <summary>How the pose reaches the Animator.</summary>
    public enum PoseDriveMode
    {
        /// <summary>Sets a trigger and the integers Interact Band and Interact Side; the Animator Controller picks the pose with its transitions.</summary>
        Parameters = 0,

        /// <summary>Plays a state by name, chosen from the list by the height of the point.</summary>
        States = 1
    }

    /// <summary>
    /// Plays a pose when the player uses something, picked by the height of the interaction point (crouch for a low one, reach
    /// up for a high one), makes the interaction take effect when the hand grabs, and moves a hand to the point with IK.
    /// It goes on the object that has the <see cref="Animator"/>, because Animation Events and IK reach only that object.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    [AddComponentMenu("Studio/Interaction/Interaction Animator")]
    public sealed class InteractionAnimator : MonoBehaviour, IInteractionGate
    {
        public const string DefaultTrigger = "Interact";
        public const string DefaultBandParameter = "InteractBand";
        public const string DefaultSideParameter = "InteractSide";

        [Tooltip("The Interactor of the player. Left empty, the one on this object or a parent is used.")]
        [SerializeField] private Interactor _interactor;

        [Header("Pose")]
        [SerializeField] private PoseDriveMode _mode = PoseDriveMode.Parameters;

        [Tooltip("Parameters mode: the trigger that starts the pose.")]
        [SerializeField] private string _triggerParameter = DefaultTrigger;

        [Tooltip("Parameters mode: an integer set to the height band of the point (0 Low, 1 Mid, 2 High, 3 Overhead). Optional.")]
        [SerializeField] private string _bandParameter = DefaultBandParameter;

        [Tooltip("Parameters mode: an integer set to the side the player approaches from (0 Front, 1 Back, 2 Left, 3 Right). Optional.")]
        [SerializeField] private string _sideParameter = DefaultSideParameter;

        [Tooltip("States mode: the Animator state to play for each height band. A band without an entry uses the nearest one that has it.")]
        [SerializeField] private List<PoseEntry> _poses = new List<PoseEntry>();

        [Tooltip("States mode: the layer of the Animator that holds the states.")]
        [SerializeField, Min(0)] private int _layer;

        [Tooltip("States mode: seconds to blend into the pose.")]
        [SerializeField, Min(0f)] private float _crossFade = 0.1f;

        [Header("Timing")]
        [Tooltip("The animation calls OnInteractionGrab (an Animation Event) when the hand reaches the object. If it never does, the interaction happens after this many seconds anyway.")]
        [SerializeField, Min(0f)] private float _grabTimeout = 0.6f;

        [Tooltip("The animation calls OnInteractionEnd when it finishes. If it never does, the pose is over after this many seconds and the player can use things again.")]
        [SerializeField, Min(0.1f)] private float _maxDuration = 2.5f;

        [Header("Hand IK (humanoid only)")]
        [Tooltip("Move the nearer hand to the interaction point. Needs a humanoid avatar and IK Pass turned on in the layer of the Animator Controller.")]
        [SerializeField] private bool _useHandIk = true;

        [Tooltip("How fast the IK blends in and out, in weight per second.")]
        [SerializeField, Min(0.1f)] private float _ikSpeed = 6f;

        [Tooltip("Within this distance of the shoulder the hand follows the point completely.")]
        [SerializeField, Min(0f)] private float _fullReach = 0.55f;

        [Tooltip("Beyond this distance of the shoulder the hand does not follow the point. In between it fades out.")]
        [SerializeField, Min(0f)] private float _maxReach = 0.85f;

        [Tooltip("Also turn the head towards the point.")]
        [SerializeField] private bool _lookAtPoint = true;

        [SerializeField, Range(0f, 1f)] private float _lookAtWeight = 0.6f;

        private readonly InteractionPoseTimeline _timeline = new InteractionPoseTimeline();
        private readonly Dictionary<int, AnimatorControllerParameterType> _parameters = new Dictionary<int, AnimatorControllerParameterType>();
        private Animator _animator;
        private Interactable _pending;
        private Vector3 _anchor;
        private PoseHand _hand = PoseHand.Right;
        private float _ikWeight;

        public PoseDriveMode Mode => _mode;

        public bool IsBusy => _timeline.IsActive;

        public PosePhase Phase => _timeline.Phase;

        public PoseHand Hand => _hand;

        public Interactor Interactor => _interactor != null ? _interactor : GetComponentInParent<Interactor>();

        public bool UseHandIk => _useHandIk;

        public string TriggerParameter => _triggerParameter;

        public string BandParameter => _bandParameter;

        public string SideParameter => _sideParameter;

        public int Layer => _layer;

        public IReadOnlyList<PoseEntry> Poses => _poses;

        public float IkWeight => _ikWeight;

        /// <summary>Raised when a pose starts, with the height and side that picked it.</summary>
        public event Action<InteractionContext> PoseStarted;

        /// <summary>Raised when the hand grabs, right after the interaction took effect.</summary>
        public event Action Grabbed;

        /// <summary>Raised when the pose is over and the player can use things again.</summary>
        public event Action PoseEnded;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (_interactor == null)
            {
                _interactor = GetComponentInParent<Interactor>();
            }

            CacheParameters();
        }

        private void OnEnable()
        {
            if (_interactor != null)
            {
                _interactor.Gate = this;
            }
        }

        private void OnDisable()
        {
            if (_interactor != null && ReferenceEquals(_interactor.Gate, this))
            {
                _interactor.Gate = null;
            }

            _timeline.Cancel();
            _pending = null;
            _ikWeight = 0f;
        }

        private void Update()
        {
            var deltaTime = Time.deltaTime;
            switch (_timeline.Tick(deltaTime))
            {
                case PoseTick.GrabTimedOut:
                    Grab();
                    break;

                case PoseTick.EndedByTimeout:
                    if (_pending != null)
                    {
                        Grab();
                    }

                    RaisePoseEnded();
                    break;
            }

            var target = _useHandIk && _timeline.IsActive ? 1f : 0f;
            _ikWeight = InteractionPoseMath.MoveWeight(_ikWeight, target, _ikSpeed, deltaTime);
        }

        public bool TryDefer(Interactor interactor, Interactable interactable)
        {
            if (!isActiveAndEnabled || _animator == null || interactor != _interactor)
            {
                return false;
            }

            if (_timeline.IsActive)
            {
                // Already playing a pose: swallow the press instead of letting it through.
                return true;
            }

            if (interactor.Current != interactable)
            {
                return false;
            }

            var context = interactor.CurrentContext;
            if (!StartPose(context))
            {
                return false;
            }

            _pending = interactable;
            _anchor = interactor.CurrentAnchor;
            var lateral = Vector3.Dot(_anchor - interactor.FeetPosition, interactor.transform.right);
            _hand = InteractionPoseMath.ChooseHand(lateral);
            _timeline.Begin(_grabTimeout, _maxDuration);

            var started = PoseStarted;
            if (started != null)
            {
                started(context);
            }

            return true;
        }

        /// <summary>Animation Event: the hand reached the object. The interaction takes effect now.</summary>
        public void OnInteractionGrab()
        {
            if (_timeline.NotifyGrab())
            {
                Grab();
            }
        }

        /// <summary>Animation Event: the pose is over. If the grab never came, it happens now so the interaction is not lost.</summary>
        public void OnInteractionEnd()
        {
            if (!_timeline.IsActive)
            {
                return;
            }

            if (_timeline.NotifyGrab())
            {
                Grab();
            }

            _timeline.NotifyEnd();
            RaisePoseEnded();
        }

        private void RaisePoseEnded()
        {
            var ended = PoseEnded;
            if (ended != null)
            {
                ended();
            }
        }

        private void Grab()
        {
            var target = _pending;
            _pending = null;
            if (target != null && _interactor != null && target.IsAvailable)
            {
                _interactor.Complete(target);
            }

            var grabbed = Grabbed;
            if (grabbed != null)
            {
                grabbed();
            }
        }

        private bool StartPose(InteractionContext context)
        {
            if (_mode == PoseDriveMode.States)
            {
                if (!InteractionPoseMath.TrySelectPose(_poses, context.Band, out var pose))
                {
                    return false;
                }

                if (!_animator.HasState(_layer, Animator.StringToHash(pose.state)))
                {
                    return false;
                }

                _animator.CrossFadeInFixedTime(pose.state, _crossFade, _layer);
                return true;
            }

            var trigger = Animator.StringToHash(_triggerParameter ?? string.Empty);
            if (!HasParameter(trigger, AnimatorControllerParameterType.Trigger))
            {
                return false;
            }

            SetInteger(_bandParameter, (int)context.Band);
            SetInteger(_sideParameter, (int)context.Side);
            _animator.SetTrigger(trigger);
            return true;
        }

        private void SetInteger(string name, int value)
        {
            if (string.IsNullOrEmpty(name))
            {
                return;
            }

            var hash = Animator.StringToHash(name);
            if (HasParameter(hash, AnimatorControllerParameterType.Int))
            {
                _animator.SetInteger(hash, value);
            }
        }

        private bool HasParameter(int hash, AnimatorControllerParameterType type)
        {
            return _parameters.TryGetValue(hash, out var found) && found == type;
        }

        private void CacheParameters()
        {
            _parameters.Clear();
            if (_animator == null || _animator.runtimeAnimatorController == null)
            {
                return;
            }

            var parameters = _animator.parameters;
            for (var i = 0; i < parameters.Length; i++)
            {
                _parameters[parameters[i].nameHash] = parameters[i].type;
            }
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_ikWeight <= 0.001f || _animator == null || !_animator.isHuman)
            {
                return;
            }

            var right = _hand == PoseHand.Right;
            var goal = right ? AvatarIKGoal.RightHand : AvatarIKGoal.LeftHand;
            var shoulder = _animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            var reach = shoulder != null
                ? InteractionPoseMath.ReachWeight(Vector3.Distance(shoulder.position, _anchor), _fullReach, _maxReach)
                : 1f;

            _animator.SetIKPositionWeight(goal, _ikWeight * reach);
            _animator.SetIKPosition(goal, _anchor);

            if (_lookAtPoint)
            {
                _animator.SetLookAtWeight(_ikWeight * _lookAtWeight);
                _animator.SetLookAtPosition(_anchor);
            }
        }

        private void OnDrawGizmosSelected()
        {
            var interactor = _interactor != null ? _interactor : GetComponentInParent<Interactor>();
            if (interactor == null)
            {
                return;
            }

            // The height bands the poses are chosen from, drawn at the feet of the player.
            var feet = interactor.FeetPosition;
            var height = interactor.BodyHeight;
            var thresholds = interactor.HeightThresholds;
            var levels = new[] { thresholds.lowMax, thresholds.midMax, thresholds.highMax };
            var colors = new[]
            {
                new Color(0.4f, 0.9f, 0.5f, 0.9f),
                new Color(1f, 0.85f, 0.3f, 0.9f),
                new Color(1f, 0.5f, 0.3f, 0.9f),
            };

            for (var i = 0; i < levels.Length; i++)
            {
                Gizmos.color = colors[i];
                Gizmos.DrawWireCube(feet + Vector3.up * (levels[i] * height), new Vector3(0.7f, 0.004f, 0.7f));
            }

            var animator = _animator != null ? _animator : GetComponent<Animator>();
            if (animator != null && animator.isHuman)
            {
                Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.5f);
                DrawReach(animator.GetBoneTransform(HumanBodyBones.RightUpperArm));
                DrawReach(animator.GetBoneTransform(HumanBodyBones.LeftUpperArm));
            }

            if (_timeline.IsActive)
            {
                Gizmos.color = new Color(1f, 0.3f, 0.3f, 1f);
                Gizmos.DrawWireSphere(_anchor, 0.05f);
            }
        }

        private void DrawReach(Transform shoulder)
        {
            if (shoulder == null)
            {
                return;
            }

            Gizmos.DrawWireSphere(shoulder.position, _fullReach);
            Gizmos.DrawWireSphere(shoulder.position, _maxReach);
        }
    }
}
