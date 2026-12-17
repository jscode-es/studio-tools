using System;
using System.Collections.Generic;

namespace Studio.Editor.Core
{
    /// <summary>
    /// Holds the modules available in the editor. <see cref="Default"/> is filled by automatic discovery;
    /// independent instances can be created for tests.
    /// </summary>
    public sealed class StudioModuleRegistry
    {
        private static StudioModuleRegistry s_default;

        private readonly List<IStudioModule> _modules = new List<IStudioModule>();
        private readonly Dictionary<string, IStudioModule> _byId = new Dictionary<string, IStudioModule>(StringComparer.Ordinal);
        private readonly List<string> _errors = new List<string>();

        /// <summary>Registry with every module discovered in the loaded editor assemblies.</summary>
        public static StudioModuleRegistry Default => s_default ??= StudioModuleDiscovery.CreateRegistry();

        public IReadOnlyList<IStudioModule> Modules => _modules;

        /// <summary>Problems found while registering or discovering modules.</summary>
        public IReadOnlyList<string> Errors => _errors;

        /// <summary>Forgets the discovered modules so the next access to <see cref="Default"/> discovers them again.</summary>
        public static void ResetDefault() => s_default = null;

        public bool TryRegister(IStudioModule module, out string error)
        {
            if (module == null)
            {
                return Fail("A null module cannot be registered.", out error);
            }

            if (string.IsNullOrWhiteSpace(module.Id))
            {
                return Fail($"Module '{module.GetType().FullName}' has an empty Id.", out error);
            }

            if (string.IsNullOrWhiteSpace(module.DisplayName))
            {
                return Fail($"Module '{module.Id}' has an empty DisplayName.", out error);
            }

            if (_byId.TryGetValue(module.Id, out var existing))
            {
                return Fail(
                    $"Module Id '{module.Id}' is already used by '{existing.GetType().FullName}'; " +
                    $"'{module.GetType().FullName}' was ignored.",
                    out error);
            }

            _modules.Add(module);
            _byId.Add(module.Id, module);
            error = null;
            return true;
        }

        public IStudioModule Find(string id)
        {
            if (id == null)
            {
                return null;
            }

            return _byId.TryGetValue(id, out var module) ? module : null;
        }

        public IReadOnlyList<IStudioModule> GetByCategory(StudioCategory category)
        {
            var result = new List<IStudioModule>();
            for (var i = 0; i < _modules.Count; i++)
            {
                if (_modules[i].Category == category)
                {
                    result.Add(_modules[i]);
                }
            }

            return result;
        }

        internal void AddError(string message) => _errors.Add(message);

        private bool Fail(string message, out string error)
        {
            _errors.Add(message);
            error = message;
            return false;
        }
    }
}
