using Studio.Editor.Core;
using UnityEditor;

namespace Studio.Editor.Modules.Settings
{
    /// <summary>Registers the Studio settings page in the module catalogue.</summary>
    public sealed class StudioSettingsModule : IStudioModule
    {
        public string Id => "studio.settings.preferences";

        public string DisplayName => "Studio Settings";

        public string Description => "Settings shared by Studio and its modules, in Project Settings.";

        public StudioCategory Category => StudioCategory.Settings;

        [MenuItem(StudioMenuPaths.Settings + "Studio Settings", false, StudioMenuPriority.Settings)]
        public static void OpenSettings()
        {
            SettingsService.OpenProjectSettings(StudioSettingsProvider.SettingsPath);
        }

        public void Open() => OpenSettings();
    }
}
