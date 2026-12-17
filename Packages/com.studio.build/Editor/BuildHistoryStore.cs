using System.IO;
using Studio.Editor.Core;
using UnityEngine;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>Keeps the local <see cref="BuildHistory"/> in <c>Library/StudioBuildManager/history.json</c>.</summary>
    internal static class BuildHistoryStore
    {
        private static string FilePath
        {
            get
            {
                var projectRoot = Directory.GetParent(Application.dataPath).FullName;
                return Path.Combine(projectRoot, "Library", "StudioBuildManager", "history.json");
            }
        }

        internal static BuildHistory Load()
        {
            try
            {
                return File.Exists(FilePath) ? BuildHistory.FromJson(File.ReadAllText(FilePath)) : new BuildHistory();
            }
            catch (IOException exception)
            {
                StudioLog.Warning("The build history could not be read: " + exception.Message);
                return new BuildHistory();
            }
        }

        internal static void Append(BuildReportData report)
        {
            try
            {
                var history = Load();
                history.Add(report);
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, history.ToJson());
            }
            catch (IOException exception)
            {
                StudioLog.Warning("The build history could not be saved: " + exception.Message);
            }
        }
    }
}
