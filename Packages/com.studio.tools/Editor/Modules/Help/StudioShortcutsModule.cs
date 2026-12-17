using Studio.Editor.Core;

namespace Studio.Editor.Modules.Help
{
    public sealed class StudioShortcutsModule : IStudioModule
    {
        public string Id => "studio.help.shortcuts";

        public string DisplayName => "Shortcuts";

        public string Description => "Keyboard and mouse shortcuts of every installed Studio tool.";

        public StudioCategory Category => StudioCategory.Help;

        public void Open() => StudioShortcutsWindow.Open();
    }
}
