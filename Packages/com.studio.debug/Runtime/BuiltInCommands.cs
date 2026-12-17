#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Text;
using UnityEngine;
using UnityEngine.Scripting;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>Commands every game gets with the console. <c>help</c> and <c>clear</c> are part of the console itself.</summary>
    internal static class BuiltInCommands
    {
        [Preserve]
        [StudioCommand("timescale", Description = "Shows or sets Time.timeScale (0 to 100).")]
        private static string TimeScale(float scale = -1f)
        {
            if (scale >= 0f)
            {
                Time.timeScale = Mathf.Clamp(scale, 0f, 100f);
            }

            return "timeScale = " + Time.timeScale.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }

        [Preserve]
        [StudioCommand("targetfps", Description = "Sets Application.targetFrameRate. Use -1 for the platform default.")]
        private static string TargetFps(int fps)
        {
            Application.targetFrameRate = fps;
            return "targetFrameRate = " + Application.targetFrameRate;
        }

        [Preserve]
        [StudioCommand("gc", Description = "Forces a garbage collection and shows the managed memory.")]
        private static string CollectGarbage()
        {
            var before = GC.GetTotalMemory(false);
            GC.Collect();
            var after = GC.GetTotalMemory(true);
            return $"Managed memory {before / 1048576f:0.0} MB -> {after / 1048576f:0.0} MB";
        }

        [Preserve]
        [StudioCommand("sysinfo", Description = "Shows the device, operating system, graphics and memory.")]
        private static string SystemInformation()
        {
            var builder = new StringBuilder();
            builder.Append("Unity ").Append(Application.unityVersion).Append(", game ").Append(Application.version);
            builder.Append("\nDevice: ").Append(SystemInfo.deviceModel);
            builder.Append("\nOS: ").Append(SystemInfo.operatingSystem);
            builder.Append("\nCPU: ").Append(SystemInfo.processorType).Append(" x").Append(SystemInfo.processorCount);
            builder.Append("\nRAM: ").Append(SystemInfo.systemMemorySize).Append(" MB");
            builder.Append("\nGPU: ").Append(SystemInfo.graphicsDeviceName).Append(" (").Append(SystemInfo.graphicsDeviceType).Append(')');
            builder.Append("\nVRAM: ").Append(SystemInfo.graphicsMemorySize).Append(" MB");
            builder.Append("\nScreen: ").Append(Screen.width).Append('x').Append(Screen.height).Append(" @ ").Append((int)Screen.dpi).Append(" dpi");
            return builder.ToString();
        }
    }
}
#endif
