using Studio.Editor.Core;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.SaveSystem
{
    /// <summary>Adds the Save System settings to <b>Project Settings &gt; Studio</b>.</summary>
    public sealed class SaveSettingsSection : IStudioSettingsSection
    {
        public string Id => "studio.save";

        public string Title => "Save System";

        public int Order => 600;

        public VisualElement CreateContent() => SaveSettingsPanel.Create();
    }
}
