using Studio.Editor.Core;

namespace Studio.Editor.Modules.SoundEvents
{
    /// <summary>Registers the Audio Manager in the module catalogue.</summary>
    public sealed class AudioManagerModule : IStudioModule
    {
        public string Id => "studio.sound.audiomanager";

        public string DisplayName => "Audio Manager";

        public string Description => "Sound Events with random variations and mixing buses, music crossfades, and a window to audition and validate them.";

        public StudioCategory Category => StudioCategory.Audio;

        public void Open() => AudioManagerWindow.Open();
    }
}
