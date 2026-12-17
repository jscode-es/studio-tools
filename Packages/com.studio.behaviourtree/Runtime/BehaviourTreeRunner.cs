using System;
using UnityEngine;
using UnityEngine.Events;

namespace Studio.Runtime.AI.BehaviourTree
{
    /// <summary>
    /// Runs a <see cref="BehaviourTreeAsset"/> on this object. The asset is copied when the runner starts, so every
    /// NPC has its own blackboard and its own node state.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Studio/AI/Behaviour Tree Runner")]
    public sealed class BehaviourTreeRunner : MonoBehaviour
    {
        [SerializeField]
        private BehaviourTreeAsset _tree;

        [Tooltip("Seconds between ticks. 0 ticks on every frame. A few ticks per second is enough for most NPCs.")]
        [SerializeField, Min(0f)]
        private float _tickInterval;

        [Tooltip("Start running when the object is enabled. Otherwise call StartTree().")]
        [SerializeField]
        private bool _autoStart = true;

        [Tooltip("Raised by 'Trigger' nodes. The text is the node's trigger name, for example 'attack'.")]
        [SerializeField]
        private UnityEvent<string> _onTrigger = new UnityEvent<string>();

        private BehaviourTreeAsset _instance;
        private BtContext _context;
        private float _sinceLastTick;
        private float _lastTickTime;
        private bool _running;

        /// <summary>Raised by Trigger nodes, for code that prefers a C# event.</summary>
        public event Action<string> Triggered;

        /// <summary>The asset this runner was given.</summary>
        public BehaviourTreeAsset Asset
        {
            get => _tree;
            set => _tree = value;
        }

        /// <summary>The running copy, or null before the tree starts. The editor reads it to show the live state.</summary>
        public BehaviourTreeAsset Instance => _instance;

        /// <summary>The values of this NPC. Null before the tree starts.</summary>
        public Blackboard Blackboard => _context?.Blackboard;

        public bool IsRunning => _running;

        public BtStatus LastStatus { get; private set; }

        public UnityEvent<string> OnTrigger => _onTrigger;

        private void OnEnable()
        {
            if (_autoStart)
            {
                StartTree();
            }
        }

        private void OnDisable()
        {
            StopTree();
        }

        private void Update()
        {
            if (!_running)
            {
                return;
            }

            _sinceLastTick += Time.deltaTime;
            if (_sinceLastTick < _tickInterval)
            {
                return;
            }

            _context.Time = Time.time;
            _context.DeltaTime = Time.time - _lastTickTime;
            _context.Frame = Time.frameCount;
            _lastTickTime = Time.time;
            _sinceLastTick = 0f;

            LastStatus = _instance.Tick(_context);
        }

        /// <summary>Starts from the beginning with a fresh copy of the tree and a fresh blackboard.</summary>
        public void StartTree()
        {
            StopTree();

            if (_tree == null)
            {
                Debug.LogWarning($"'{name}' has a Behaviour Tree Runner without a tree.", this);
                return;
            }

            _instance = Instantiate(_tree);
            _instance.name = _tree.name;
            _instance.Resolve();
            if (_instance.Root == null)
            {
                Debug.LogWarning($"The tree '{_tree.name}' has no Root node. Open it in Studio > AI > Behaviour Tree.", _tree);
                Destroy(_instance);
                _instance = null;
                return;
            }

            _context = new BtContext(Blackboard.FromEntries(_instance.BlackboardEntries), gameObject) { Runner = this };
            _sinceLastTick = _tickInterval;
            _lastTickTime = Time.time;
            LastStatus = BtStatus.Inactive;
            _running = true;
        }

        /// <summary>Interrupts the tree and throws the running copy away.</summary>
        public void StopTree()
        {
            if (_instance != null && _context != null)
            {
                _instance.Abort(_context);
            }

            _running = false;
            if (_instance != null)
            {
                Destroy(_instance);
            }

            _instance = null;
            _context = null;
        }

        /// <summary>Raises the trigger event and the C# event. Used by Trigger nodes; game code may call it too.</summary>
        public void RaiseTrigger(string triggerName)
        {
            _onTrigger.Invoke(triggerName);
            Triggered?.Invoke(triggerName);
        }
    }
}
