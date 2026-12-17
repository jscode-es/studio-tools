using System;
using System.Globalization;

namespace Studio.Editor.Modules.SaveSystem
{
    /// <summary>How the save windows write dates, play times and sizes. Always the invariant culture, so the text is stable.</summary>
    public static class SaveFormat
    {
        public static string Date(DateTime? utc)
        {
            return utc.HasValue
                ? utc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                : "unknown date";
        }

        public static string PlayTime(float seconds)
        {
            var span = TimeSpan.FromSeconds(Math.Max(0f, seconds));
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", (int)span.TotalHours, span.Minutes, span.Seconds);
        }

        public static string Size(long bytes)
        {
            if (bytes < 1024L)
            {
                return bytes.ToString(CultureInfo.InvariantCulture) + " B";
            }

            if (bytes < 1024L * 1024L)
            {
                return (bytes / 1024d).ToString("0.#", CultureInfo.InvariantCulture) + " KB";
            }

            return (bytes / (1024d * 1024d)).ToString("0.##", CultureInfo.InvariantCulture) + " MB";
        }
    }
}
