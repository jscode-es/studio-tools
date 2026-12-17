using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Studio.Editor.Core;
using UnityEngine;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>
    /// Keeps the size reports of the latest builds in the <c>Library</c> folder (local to each machine, not committed) and a
    /// copy next to each build, so a report survives a cleaned <c>Library</c> and travels with the build it describes.
    /// </summary>
    internal static class BuildSizeStore
    {
        internal const int Capacity = 30;
        internal const string BuildFolderFileName = "studio-build-size.json";

        private static string Folder
        {
            get
            {
                var projectRoot = Directory.GetParent(Application.dataPath).FullName;
                return Path.Combine(projectRoot, "Library", "StudioBuildSize");
            }
        }

        /// <summary>Saves the report and returns the file it was written to, or null when it could not be written.</summary>
        internal static string Save(BuildSizeReport report, string buildOutputDirectory)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            try
            {
                if (string.IsNullOrEmpty(report.id))
                {
                    report.id = MakeId(report);
                }

                Directory.CreateDirectory(Folder);
                var path = Path.Combine(Folder, report.id + ".json");
                File.WriteAllText(path, report.ToJson());
                Prune();

                if (!string.IsNullOrEmpty(buildOutputDirectory) && Directory.Exists(buildOutputDirectory))
                {
                    File.WriteAllText(Path.Combine(buildOutputDirectory, BuildFolderFileName), report.ToJson());
                }

                return path;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                StudioLog.Warning("The build size report could not be saved: " + exception.Message);
                return null;
            }
        }

        /// <summary>All saved reports, newest first.</summary>
        internal static List<BuildSizeReport> LoadAll()
        {
            var reports = new List<BuildSizeReport>();
            try
            {
                if (!Directory.Exists(Folder))
                {
                    return reports;
                }

                foreach (var file in Directory.GetFiles(Folder, "*.json"))
                {
                    var report = BuildSizeReport.FromJson(File.ReadAllText(file));
                    if (report != null)
                    {
                        if (string.IsNullOrEmpty(report.id))
                        {
                            report.id = Path.GetFileNameWithoutExtension(file);
                        }

                        reports.Add(report);
                    }
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                StudioLog.Warning("The build size reports could not be read: " + exception.Message);
            }

            reports.Sort((a, b) => string.CompareOrdinal(b.finishedUtc, a.finishedUtc));
            return reports;
        }

        /// <summary>The most recent saved report of the same profile and platform, or null.</summary>
        internal static BuildSizeReport FindPrevious(string profileName, string platform)
        {
            foreach (var report in LoadAll())
            {
                if (report.profileName == profileName && report.platform == platform)
                {
                    return report;
                }
            }

            return null;
        }

        internal static void Delete(BuildSizeReport report)
        {
            try
            {
                var path = Path.Combine(Folder, report.id + ".json");
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                StudioLog.Warning("The build size report could not be deleted: " + exception.Message);
            }
        }

        internal static string MakeId(BuildSizeReport report)
        {
            var stamp = string.IsNullOrEmpty(report.finishedUtc)
                ? DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture)
                : new string(Array.FindAll(report.finishedUtc.ToCharArray(), char.IsDigit));
            return stamp + "-" + Sanitize(report.profileName) + "-b" + report.buildNumber.ToString(CultureInfo.InvariantCulture);
        }

        internal static string Sanitize(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "build";
            }

            var invalid = Path.GetInvalidFileNameChars();
            var chars = name.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                if (Array.IndexOf(invalid, chars[i]) >= 0 || char.IsWhiteSpace(chars[i]))
                {
                    chars[i] = '-';
                }
            }

            return new string(chars);
        }

        private static void Prune()
        {
            var files = Directory.GetFiles(Folder, "*.json");
            if (files.Length <= Capacity)
            {
                return;
            }

            Array.Sort(files, StringComparer.Ordinal);
            for (var i = 0; i < files.Length - Capacity; i++)
            {
                File.Delete(files[i]);
            }
        }
    }
}
