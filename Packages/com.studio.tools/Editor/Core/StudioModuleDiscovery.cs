using System;
using UnityEditor;

namespace Studio.Editor.Core
{
    /// <summary>Finds every <see cref="IStudioModule"/> implementation using Unity's <see cref="TypeCache"/>.</summary>
    internal static class StudioModuleDiscovery
    {
        internal static StudioModuleRegistry CreateRegistry()
        {
            var registry = new StudioModuleRegistry();
            var types = TypeCache.GetTypesDerivedFrom<IStudioModule>();

            var sorted = new Type[types.Count];
            for (var i = 0; i < types.Count; i++)
            {
                sorted[i] = types[i];
            }

            // Deterministic order regardless of assembly load order.
            Array.Sort(sorted, (a, b) => string.CompareOrdinal(a.FullName, b.FullName));

            foreach (var type in sorted)
            {
                if (type.IsAbstract || type.IsInterface || type.IsGenericTypeDefinition || !type.IsVisible)
                {
                    continue;
                }

                if (type.GetConstructor(Type.EmptyTypes) == null)
                {
                    ReportFailure(registry, $"Module '{type.FullName}' needs a public parameterless constructor.");
                    continue;
                }

                IStudioModule module;
                try
                {
                    module = (IStudioModule)Activator.CreateInstance(type);
                }
                catch (Exception exception)
                {
                    ReportFailure(registry, $"Module '{type.FullName}' could not be created: {exception.Message}");
                    StudioLog.Exception($"Module '{type.FullName}' failed during creation.", exception);
                    continue;
                }

                if (!registry.TryRegister(module, out var error))
                {
                    StudioLog.Warning(error);
                }
            }

            return registry;
        }

        private static void ReportFailure(StudioModuleRegistry registry, string message)
        {
            registry.AddError(message);
            StudioLog.Warning(message);
        }
    }
}
