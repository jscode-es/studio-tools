namespace Studio.Editor.Core
{
    /// <summary>Finds every <see cref="IStudioModule"/> implementation using Unity's TypeCache.</summary>
    internal static class StudioModuleDiscovery
    {
        internal static StudioModuleRegistry CreateRegistry()
        {
            var registry = new StudioModuleRegistry();

            var modules = StudioTypeDiscovery.CreateInstances<IStudioModule>(message =>
            {
                registry.AddError("Module " + message);
                StudioLog.Warning("Module " + message);
            });

            foreach (var module in modules)
            {
                if (!registry.TryRegister(module, out var error))
                {
                    StudioLog.Warning(error);
                }
            }

            return registry;
        }
    }
}
