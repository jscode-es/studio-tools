using Studio.Editor.Core;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.SoundEvents
{
    /// <summary>Adds the Audio Manager settings to <b>Project Settings &gt; Studio</b>.</summary>
    public sealed class AudioManagerSettingsSection : IStudioSettingsSection
    {
        public string Id => "studio.sound.audiomanager";

        public string Title => "Audio Manager";

        public int Order => 500;

        public VisualElement CreateContent() => AudioSettingsPanel.Create();
    }
}
