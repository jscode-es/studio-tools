using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    /// <summary>What a node can see while it runs: its owner, the blackboard and the clock.</summary>
    public sealed class BtContext
    {
        private readonly Dictionary<Type, Component> _components = new Dictionary<Type, Component>();

        public BtContext(Blackboard blackboard, GameObject owner = null)
        {
            Blackboard = blackboard ?? new Blackboard();
            Owner = owner;
        }

        /// <summary>The object that runs the tree. Can be null in tests.</summary>
        public GameObject Owner { get; }

        public Transform Transform => Owner != null ? Owner.transform : null;

        public Blackboard Blackboard { get; }

        /// <summary>The runner, so nodes can raise triggers. Null when the tree is not ticked by a runner.</summary>
        public BehaviourTreeRunner Runner { get; set; }

        /// <summary>The time of this tick, in seconds.</summary>
        public float Time { get; set; }

        /// <summary>Seconds since the previous tick of the tree.</summary>
        public float DeltaTime { get; set; }

        /// <summary>The frame of this tick. Nodes keep it to show when they last ran.</summary>
        public int Frame { get; set; }

        /// <summary>A component of the owner, found once and remembered. Null when the owner has none.</summary>
        public T Get<T>() where T : Component
        {
            if (Owner == null)
            {
                return null;
            }

            if (_components.TryGetValue(typeof(T), out var cached) && cached != null)
            {
                return (T)cached;
            }

            var found = Owner.GetComponent<T>();
            if (found != null)
            {
                _components[typeof(T)] = found;
            }

            return found;
        }
    }
}
