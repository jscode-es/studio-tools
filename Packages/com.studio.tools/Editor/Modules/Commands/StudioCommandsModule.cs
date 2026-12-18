using Studio.Editor.Core;

namespace Studio.Editor.Modules.Commands
{
    /// <summary>Registers the Commands window in the module catalogue.</summary>
    public sealed class StudioCommandsModule : IStudioModule
    {
        public string Id => "studio.commands";

        public string DisplayName => "Commands";

        public string Description => "Runs Studio operations without opening their windows, the same ones a script or an AI agent calls through the Unity CLI.";

        public StudioCategory Category => StudioCategory.QADebug;

        public void Open() => StudioCommandsWindow.Open();
    }
}
