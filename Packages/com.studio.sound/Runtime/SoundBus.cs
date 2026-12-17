using System;

namespace Studio.Runtime.Sound
{
    /// <summary>The mixing buses every Sound Event belongs to. Their volumes are adjusted independently.</summary>
    public enum SoundBus
    {
        Music,
        Sfx,
        Ambience,
        Ui,
    }

    public static class SoundBusInfo
    {
        public static readonly int Count = Enum.GetValues(typeof(SoundBus)).Length;

        public static string DisplayName(SoundBus bus)
        {
            switch (bus)
            {
                case SoundBus.Music:
                    return "Music";
                case SoundBus.Sfx:
                    return "SFX";
                case SoundBus.Ambience:
                    return "Ambience";
                case SoundBus.Ui:
                    return "UI";
                default:
                    return bus.ToString();
            }
        }
    }
}
