using Studio.Runtime.Sound;
using UnityEngine;

namespace Studio.Runtime.UIKit.Bridges
{
    /// <summary>
    /// Sends the volume sliders of the options menu to the Audio Manager: the master volume, the music bus and the
    /// effects volume, which also drives ambience and UI sounds.
    /// </summary>
    internal sealed class SoundOptionsBridge : IOptionsBridge
    {
        public void Apply(StudioOptionsData data)
        {
            StudioAudio.SetMasterVolume(data.masterVolume);
            StudioAudio.SetBusVolume(SoundBus.Music, data.musicVolume);
            StudioAudio.SetBusVolume(SoundBus.Sfx, data.sfxVolume);
            StudioAudio.SetBusVolume(SoundBus.Ambience, data.sfxVolume);
            StudioAudio.SetBusVolume(SoundBus.Ui, data.sfxVolume);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            StudioOptions.AddBridge(new SoundOptionsBridge());
        }
    }
}
