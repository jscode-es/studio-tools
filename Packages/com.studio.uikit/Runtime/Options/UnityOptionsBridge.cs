using UnityEngine;

namespace Studio.Runtime.UIKit
{
    /// <summary>Applies the display options that belong to Unity itself: quality level, vertical sync, resolution and full screen.</summary>
    internal sealed class UnityOptionsBridge : IOptionsBridge
    {
        public void Apply(StudioOptionsData data)
        {
            if (data.qualityLevel >= 0 && data.qualityLevel < QualitySettings.names.Length)
            {
                QualitySettings.SetQualityLevel(data.qualityLevel, true);
            }

            QualitySettings.vSyncCount = data.vsync ? 1 : 0;

            var mode = data.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (data.width > 0 && data.height > 0)
            {
                Screen.SetResolution(data.width, data.height, mode);
            }
            else
            {
                Screen.fullScreenMode = mode;
            }
        }
    }
}
