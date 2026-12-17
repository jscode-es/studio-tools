using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    /// <summary>
    /// A node of a behaviour tree. Derive from it to add your own actions and conditions: override
    /// <see cref="OnUpdate"/> and return Success, Failure or Running. Add <see cref="BtNodeAttribute"/> so it shows up in the editor.
    /// </summary>
    /// <remarks>
    /// Nodes are stored by reference inside a <see cref="BehaviourTreeAsset"/>, so every serialised field of a node is
    /// edited in the node inspector. Each runner works on its own copy of the asset, so a node can keep state in fields.
    /// </remarks>
    [Serializable]
    public abstract class BtNode
    {
        [SerializeField, HideInInspector]
        private string _id = Guid.NewGuid().ToString("N");

        [SerializeField, HideInInspector]
        private Vector2 _position;

        [SerializeField, HideInInspector]
        private List<string> _childIds = new List<string>();

        private readonly List<BtNode> _children = new List<BtNode>();
        private bool _started;

        /// <summary>Unique inside its tree. Never changes.</summary>
        public string Id => _id;

        /// <summary>Where the node sits in the editor canvas.</summary>
        public Vector2 Position
        {
            get => _position;
            set => _position = value;
        }

        /// <summary>The ids of the children, in execution order.</summary>
        public IReadOnlyList<string> ChildIds => _childIds;

        /// <summary>The children, once <see cref="ResolveChildren"/> has run.</summary>
        public IReadOnlyList<BtNode> Children => _children;

        /// <summary>How many children the node accepts: 0 for actions and conditions, 1 for decorators, many for composites.</summary>
        public virtual int MaxChildren => 0;

        /// <summary>False for the root, which cannot be the child of anything.</summary>
        public virtual bool AcceptsParent => true;

        /// <summary>The result of the last tick, for the debugger.</summary>
        public BtStatus LastStatus { get; private set; }

        /// <summary>The frame of the last tick, for the debugger.</summary>
        public int LastTickFrame { get; private set; }

        /// <summary>True between the tick that started the node and the one that finished it.</summary>
        public bool IsRunning => _started;

        public string DisplayName => BtNodeInfo.NameOf(GetType());

        /// <summary>The blackboard keys the node reads or writes, so the validator can check they are declared.</summary>
        public virtual IEnumerable<string> BlackboardKeys
        {
            get { yield break; }
        }

        /// <summary>Adds a message for each problem in the node's own settings.</summary>
        public virtual void Validate(IList<string> problems)
        {
        }

        // ------------------------------------------------------------ Structure

        /// <summary>Used by the editor and tests. Prefer <see cref="BtGraph"/>, which keeps the rules of the tree.</summary>
        public void AddChildId(string id)
        {
            if (!string.IsNullOrEmpty(id) && !_childIds.Contains(id))
            {
                _childIds.Add(id);
            }
        }

        public bool RemoveChildId(string id)
        {
            return _childIds.Remove(id);
        }

        /// <summary>Replaces the order of the children. The ids must be the same ones the node already has.</summary>
        public void SetChildOrder(IReadOnlyList<string> orderedIds)
        {
            if (orderedIds == null || orderedIds.Count != _childIds.Count)
            {
                return;
            }

            _childIds.Clear();
            for (var i = 0; i < orderedIds.Count; i++)
            {
                _childIds.Add(orderedIds[i]);
            }
        }

        /// <summary>Links the node to its children objects. Ids that no longer exist are skipped.</summary>
        public void ResolveChildren(IReadOnlyDictionary<string, BtNode> byId)
        {
            _children.Clear();
            for (var i = 0; i < _childIds.Count; i++)
            {
                if (byId.TryGetValue(_childIds[i], out var child) && child != null)
                {
                    _children.Add(child);
                }
            }
        }

        // ------------------------------------------------------------ Execution

        /// <summary>Runs the node for one tick. Starts it when it was not running, and stops it when it finishes.</summary>
        public BtStatus Tick(BtContext context)
        {
            if (!_started)
            {
                _started = true;
                OnStart(context);
            }

            var status = OnUpdate(context);
            LastStatus = status;
            LastTickFrame = context.Frame;

            if (status != BtStatus.Running)
            {
                _started = false;
                OnStop(context);
            }

            return status;
        }

        /// <summary>Interrupts the node and everything below it. Does nothing when the node is not running.</summary>
        public void Abort(BtContext context)
        {
            if (!_started)
            {
                return;
            }

            for (var i = 0; i < _children.Count; i++)
            {
                _children[i].Abort(context);
            }

            _started = false;
            LastStatus = BtStatus.Inactive;
            OnStop(context);
        }

        /// <summary>Called when the node begins running.</summary>
        protected virtual void OnStart(BtContext context)
        {
        }

        /// <summary>Called on every tick while the node runs. Return Running to be called again next tick.</summary>
        protected abstract BtStatus OnUpdate(BtContext context);

        /// <summary>Called when the node finishes or is interrupted. Release or restore anything OnStart changed.</summary>
        protected virtual void OnStop(BtContext context)
        {
        }
    }
}
