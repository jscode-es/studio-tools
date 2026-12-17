using Studio.Editor.Core;

namespace Studio.Editor.Modules.Help
{
    /// <summary>Registers the "About Studio" window in the module catalogue.</summary>
    public sealed class StudioHelpModule : IStudioModule
    {
        public string Id => "studio.help.about";

        public string DisplayName => "About Studio";

        public string Description => "Installed version, environment and project links.";

        public StudioCategory Category => StudioCategory.Help;

        public void Open() => StudioAboutWindow.Open();
    }
}
