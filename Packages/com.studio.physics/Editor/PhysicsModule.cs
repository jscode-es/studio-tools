using Studio.Editor.Core;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>Registers the Physics tools in the module catalogue.</summary>
    public sealed class PhysicsModule : IStudioModule
    {
        public string Id => "studio.physics.tools";

        public string DisplayName => "Physics";

        public string Description => "Layer and collision matrix presets, a physics validator, physics material presets and a collider debugger, on native Unity physics.";

        public StudioCategory Category => StudioCategory.Physics;

        public void Open() => PhysicsWindow.Open();
    }
}
