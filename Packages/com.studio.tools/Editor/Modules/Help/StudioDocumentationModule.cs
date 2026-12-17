using Studio.Editor.Core;

namespace Studio.Editor.Modules.Help
{
    /// <summary>Registers the documentation window in the module catalogue.</summary>
    public sealed class StudioDocumentationModule : IStudioModule
    {
        public string Id => "studio.help.documentation";

        public string DisplayName => "Documentation";

        public string Description => "Guides and screenshots of every installed Studio tool.";

        public StudioCategory Category => StudioCategory.Help;

        public void Open() => StudioDocumentationWindow.Open();
    }
}
