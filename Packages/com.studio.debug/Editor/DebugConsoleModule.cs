using Studio.Editor.Core;

namespace Studio.Editor.Modules.DebugConsole
{
    /// <summary>Registers the Debug Console in the module catalogue.</summary>
    public sealed class DebugConsoleModule : IStudioModule
    {
        public string Id => "studio.debug.console";

        public string DisplayName => "Debug Console";

        public string Description => "In-game console with logs, performance stats and commands, for the Editor and development builds.";

        public StudioCategory Category => StudioCategory.QADebug;

        public void Open() => DebugConsoleWindow.Open();
    }
}
