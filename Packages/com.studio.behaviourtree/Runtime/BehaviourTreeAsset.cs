using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    /// <summary>
    /// A behaviour tree stored as an asset: its nodes and the blackboard values it starts with. Edit it with
    /// <b>Studio &gt; AI &gt; Behaviour Tree</b>; run it with a <see cref="BehaviourTreeRunner"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "NewBehaviourTree", menuName = "Studio/AI/Behaviour Tree")]
    public sealed class BehaviourTreeAsset : ScriptableObject
    {
        [SerializeReference]
        private List<BtNode> _nodes = new List<BtNode>();

        [Tooltip("Values every runner starts with. Nodes find them by name.")]
        [SerializeField]
        private List<BlackboardEntry> _blackboard = new List<BlackboardEntry>();

        private BtNode _root;

        /// <summary>All the nodes, connected or not. Use <see cref="BtGraph"/> to change how they connect.</summary>
        public List<BtNode> Nodes => _nodes;

        public IReadOnlyList<BlackboardEntry> BlackboardEntries => _blackboard;

        public List<BlackboardEntry> BlackboardEntryList => _blackboard;

        /// <summary>The Root node, or null when the tree has none.</summary>
        public BtNode Root
        {
            get
            {
                if (_root == null)
                {
                    _root = FindRoot();
                }

                return _root;
            }
        }

        public BtNode Find(string id) => BtGraph.Find(_nodes, id);

        /// <summary>Creates the Root node when the tree has none. Returns it.</summary>
        public BtNode EnsureRoot()
        {
            var root = FindRoot();
            if (root == null)
            {
                root = new BtRoot();
                _nodes.Insert(0, root);
            }

            _root = root;
            return root;
        }

        /// <summary>Creates a node of the given type at a position of the canvas.</summary>
        public BtNode AddNode(Type nodeType, Vector2 position)
        {
            if (nodeType == null || nodeType.IsAbstract || !typeof(BtNode).IsAssignableFrom(nodeType))
            {
                throw new ArgumentException("The type must be a concrete BtNode.", nameof(nodeType));
            }

            var node = (BtNode)Activator.CreateInstance(nodeType);
            node.Position = position;
            _nodes.Add(node);
            return node;
        }

        public bool RemoveNode(string id)
        {
            var node = Find(id);
            if (node is BtRoot)
            {
                return false;
            }

            var removed = BtGraph.RemoveNode(_nodes, id);
            if (removed)
            {
                _root = null;
            }

            return removed;
        }

        /// <summary>
        /// Links every node to its children objects. Call it once on a copy before ticking it, and again after
        /// changing the structure.
        /// </summary>
        public void Resolve()
        {
            var byId = BtGraph.Index(_nodes);
            for (var i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i] != null)
                {
                    _nodes[i].ResolveChildren(byId);
                }
            }

            _root = FindRoot();
        }

        public BtStatus Tick(BtContext context)
        {
            var root = Root;
            return root == null ? BtStatus.Failure : root.Tick(context);
        }

        /// <summary>Interrupts everything that is running.</summary>
        public void Abort(BtContext context)
        {
            var root = Root;
            if (root != null)
            {
                root.Abort(context);
            }
        }

        public List<BtIssue> Validate() => BehaviourTreeValidator.Validate(_nodes, _blackboard);

        private BtNode FindRoot()
        {
            for (var i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i] is BtRoot)
                {
                    return _nodes[i];
                }
            }

            return null;
        }
    }
}
