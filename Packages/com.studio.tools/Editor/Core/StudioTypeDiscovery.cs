using System;
using System.Collections.Generic;
using UnityEditor;

namespace Studio.Editor.Core
{
    /// <summary>Creates an instance of every public implementation of an interface found by <see cref="TypeCache"/>.</summary>
    internal static class StudioTypeDiscovery
    {
        internal static List<T> CreateInstances<T>(Action<string> reportProblem) where T : class
        {
            var types = TypeCache.GetTypesDerivedFrom<T>();
            var sorted = new Type[types.Count];
            for (var i = 0; i < types.Count; i++)
            {
                sorted[i] = types[i];
            }

            // Deterministic order regardless of assembly load order.
            Array.Sort(sorted, (a, b) => string.CompareOrdinal(a.FullName, b.FullName));

            var instances = new List<T>();
            foreach (var type in sorted)
            {
                if (type.IsAbstract || type.IsInterface || type.IsGenericTypeDefinition || !type.IsVisible)
                {
                    continue;
                }

                if (type.GetConstructor(Type.EmptyTypes) == null)
                {
                    reportProblem($"'{type.FullName}' needs a public parameterless constructor.");
                    continue;
                }

                try
                {
                    instances.Add((T)Activator.CreateInstance(type));
                }
                catch (Exception exception)
                {
                    reportProblem($"'{type.FullName}' could not be created: {exception.Message}");
                    StudioLog.Exception($"'{type.FullName}' failed during creation.", exception);
                }
            }

            return instances;
        }
    }
}
