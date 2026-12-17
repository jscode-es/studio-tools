using Studio.Editor.Core;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.DebugConsole
{
    /// <summary>Adds the Debug Console settings to <b>Project Settings &gt; Studio</b>.</summary>
    public sealed class DebugConsoleSettingsSection : IStudioSettingsSection
    {
        public string Id => "studio.debug.console";

        public string Title => "Debug Console";

        public int Order => 300;

        public VisualElement CreateContent() => DebugConsoleSettingsPanel.Create();
    }
}
