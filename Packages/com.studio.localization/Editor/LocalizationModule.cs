using Studio.Editor.Core;

namespace Studio.Editor.Modules.Localization
{
    /// <summary>Registers the Localization tools in the module catalogue.</summary>
    public sealed class LocalizationModule : IStudioModule
    {
        public string Id => "studio.localization.tools";

        public string DisplayName => "Localization";

        public string Description => "Language status, CSV import and export, key search and texts that are not localized, on top of the Unity Localization package.";

        public StudioCategory Category => StudioCategory.Localization;

        public void Open() => LocalizationWindow.Open();
    }
}
