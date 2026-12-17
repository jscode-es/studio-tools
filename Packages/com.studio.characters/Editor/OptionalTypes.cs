using System;
using UnityEngine;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>
    /// Components of other Studio packages that Character Setup can add when they are installed. They are found by
    /// name, so Character Setup does not depend on them and works without them.
    /// </summary>
    public static class OptionalTypes
    {
        public const string BehaviourTreeRunner = "Studio.Runtime.AI.BehaviourTree.BehaviourTreeRunner, Studio.Runtime.AI.BehaviourTree";

        public const string PlayerAnimatorDriver = "Studio.Runtime.Characters.PlayerAnimatorDriver, Studio.Runtime.Characters.Controller";

        /// <summary>The component type, or null when its package is not installed.</summary>
        public static Type Find(string assemblyQualifiedName)
        {
            return Type.GetType(assemblyQualifiedName, false);
        }

        /// <summary>Adds the component to the object when its package is installed. Returns whether it was added.</summary>
        public static bool TryAdd(GameObject target, string assemblyQualifiedName)
        {
            var type = Find(assemblyQualifiedName);
            if (type == null || !typeof(Component).IsAssignableFrom(type))
            {
                return false;
            }

            if (target.GetComponent(type) != null)
            {
                return true;
            }

            return target.AddComponent(type) != null;
        }
    }
}
