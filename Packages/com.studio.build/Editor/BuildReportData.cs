using System;
using System.Collections.Generic;
using System.Globalization;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>Possible outcomes of a build, stored by name in the report so the file stays readable.</summary>
    public static class BuildStatus
    {
        public const string Succeeded = "Succeeded";
        public const string Failed = "Failed";

        /// <summary>The build never started: invalid profile or a failed pre-build check.</summary>
        public const string Blocked = "Blocked";
    }

    /// <summary>Result of one pre-build check, as stored in the report.</summary>
    [Serializable]
    public sealed class PreflightReportEntry
    {
        public string title;
        public int errors;
        public int warnings;
        public string summary;
    }

    /// <summary>
    /// What happened in one build. Serialized as JSON next to the build (<c>studio-build-report.json</c>)
    /// and kept in the local build history. Public fields because <c>JsonUtility</c> needs them.
    /// </summary>
    [Serializable]
    public sealed class BuildReportData
    {
        public const string FileName = "studio-build-report.json";

        public string profileName;
        public string platform;
        public string version;
        public int buildNumber;
        public string status;
        public string message;
        public string outputPath;
        public long sizeBytes;
        public double durationSeconds;
        public int warningCount;
        public int errorCount;
        public string finishedUtc;
        public List<PreflightReportEntry> preflight = new List<PreflightReportEntry>();

        public bool Succeeded => status == BuildStatus.Succeeded;

        public static BuildReportData ForPlan(BuildPlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            return new BuildReportData
            {
                profileName = plan.ProfileName,
                platform = plan.Platform.ToString(),
                version = plan.Version,
                buildNumber = plan.BuildNumber,
                outputPath = plan.OutputDirectory,
            };
        }

        /// <summary>A report for a build that could not even be planned.</summary>
        public static BuildReportData ForInvalidProfile(StudioBuildProfile profile, IReadOnlyList<string> errors, DateTime utcNow)
        {
            return new BuildReportData
            {
                profileName = profile.Name,
                platform = profile.Platform.ToString(),
                version = string.Empty,
                buildNumber = 0,
                status = BuildStatus.Blocked,
                message = string.Join(" ", errors),
                finishedUtc = FormatUtc(utcNow),
            };
        }

        public static string FormatUtc(DateTime utc)
        {
            return utc.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Human-readable formatting for report values.</summary>
    public static class BuildReportFormat
    {
        public static string Size(long bytes)
        {
            if (bytes < 0)
            {
                bytes = 0;
            }

            const double Kilo = 1024d;
            if (bytes < Kilo)
            {
                return bytes.ToString(CultureInfo.InvariantCulture) + " B";
            }

            var units = new[] { "KB", "MB", "GB", "TB" };
            var value = bytes / Kilo;
            var unit = 0;
            while (value >= Kilo && unit < units.Length - 1)
            {
                value /= Kilo;
                unit++;
            }

            return value.ToString("0.#", CultureInfo.InvariantCulture) + " " + units[unit];
        }

        public static string Duration(double seconds)
        {
            if (seconds < 0)
            {
                seconds = 0;
            }

            var total = (long)Math.Round(seconds);
            if (total < 60)
            {
                return total.ToString(CultureInfo.InvariantCulture) + "s";
            }

            var minutes = total / 60;
            var rest = total % 60;
            if (minutes < 60)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0}m {1:00}s", minutes, rest);
            }

            return string.Format(CultureInfo.InvariantCulture, "{0}h {1:00}m", minutes / 60, minutes % 60);
        }
    }
}
