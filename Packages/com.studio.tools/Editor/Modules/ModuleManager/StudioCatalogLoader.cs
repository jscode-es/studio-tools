using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Studio.Editor.Core;
using UnityEditor;

namespace Studio.Editor.Modules.ModuleManager
{
    public readonly struct StudioCatalogLoadResult
    {
        private StudioCatalogLoadResult(StudioCatalog catalog, string error)
        {
            Catalog = catalog;
            Error = error;
        }

        public StudioCatalog Catalog { get; }

        public string Error { get; }

        public static StudioCatalogLoadResult Success(StudioCatalog catalog) => new StudioCatalogLoadResult(catalog, null);

        public static StudioCatalogLoadResult Failure(string error) => new StudioCatalogLoadResult(null, error);
    }

    /// <summary>
    /// Reads <c>catalog/modules.json</c> without blocking the editor. By default it keeps a shallow clone of the
    /// repository under <c>Library/StudioCatalog</c> using the user's own Git credentials, so it works with private
    /// repositories exactly like the Package Manager does. For development, the editor preference
    /// <see cref="LocalPathPreferenceKey"/> can point to a local copy of the catalog file.
    /// </summary>
    public static class StudioCatalogLoader
    {
        public const string DefaultRepository = "https://github.com/jscode-es/studio-tools.git";
        public const string LocalPathPreferenceKey = "Studio.CatalogLocalPath";

        private const int GitTimeoutMilliseconds = 90000;

        public static string DescribeSource()
        {
            var local = EditorPrefs.GetString(LocalPathPreferenceKey, string.Empty).Trim();
            return local.Length > 0 ? $"Local file: {local}" : $"Git: {DefaultRepository}";
        }

        public static async Task<StudioCatalogLoadResult> LoadAsync()
        {
            // Unity APIs are read on the main thread; only file and process work runs in the background.
            var localPath = EditorPrefs.GetString(LocalPathPreferenceKey, string.Empty).Trim();
            var projectRoot = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            var cacheFolder = Path.Combine(projectRoot, "Library", "StudioCatalog");

            string json;
            string error;
            try
            {
                (json, error) = await Task.Run(() => ReadCatalogText(localPath, cacheFolder));
            }
            catch (Exception exception)
            {
                return StudioCatalogLoadResult.Failure(exception.Message);
            }

            if (error != null)
            {
                return StudioCatalogLoadResult.Failure(error);
            }

            // JsonUtility is used back on the main thread.
            return StudioCatalog.TryParse(json, out var catalog, out var parseError)
                ? StudioCatalogLoadResult.Success(catalog)
                : StudioCatalogLoadResult.Failure(parseError);
        }

        private static (string json, string error) ReadCatalogText(string localPath, string cacheFolder)
        {
            if (localPath.Length > 0)
            {
                if (!File.Exists(localPath))
                {
                    return (null, $"Catalog file not found: {localPath}");
                }

                return (File.ReadAllText(localPath), null);
            }

            var syncError = SyncCache(cacheFolder);
            if (syncError != null)
            {
                return (null, syncError);
            }

            var file = Path.Combine(cacheFolder, "catalog", "modules.json");
            if (!File.Exists(file))
            {
                return (null, "The repository does not contain catalog/modules.json.");
            }

            return (File.ReadAllText(file), null);
        }

        private static string SyncCache(string cacheFolder)
        {
            if (!Directory.Exists(Path.Combine(cacheFolder, ".git")))
            {
                if (Directory.Exists(cacheFolder) && Directory.GetFileSystemEntries(cacheFolder).Length > 0)
                {
                    return $"'{cacheFolder}' exists but is not a Git clone. Delete that folder and refresh.";
                }

                Directory.CreateDirectory(Path.GetDirectoryName(cacheFolder));
                return RunGit(null, "clone", "--depth", "1", DefaultRepository, cacheFolder);
            }

            return RunGit(cacheFolder, "fetch", "--depth", "1", "origin", "HEAD")
                   ?? RunGit(cacheFolder, "reset", "--hard", "FETCH_HEAD");
        }

        /// <summary>Runs git and returns an error message, or null when it succeeded.</summary>
        private static string RunGit(string workingDirectory, params string[] arguments)
        {
            var info = new ProcessStartInfo("git")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            if (workingDirectory != null)
            {
                info.WorkingDirectory = workingDirectory;
            }

            foreach (var argument in arguments)
            {
                info.ArgumentList.Add(argument);
            }

            // Never wait for an interactive prompt: the credential manager is still used.
            info.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";

            try
            {
                using (var process = Process.Start(info))
                {
                    if (process == null)
                    {
                        return "Git could not be started.";
                    }

                    var standardError = process.StandardError.ReadToEndAsync();
                    process.StandardOutput.ReadToEndAsync();

                    if (!process.WaitForExit(GitTimeoutMilliseconds))
                    {
                        try
                        {
                            process.Kill();
                        }
                        catch (InvalidOperationException)
                        {
                            // The process ended between the timeout and the kill.
                        }

                        return $"git {arguments[0]} timed out after {GitTimeoutMilliseconds / 1000} seconds.";
                    }

                    process.WaitForExit();
                    return process.ExitCode == 0
                        ? null
                        : $"git {arguments[0]} failed: {standardError.Result.Trim()}";
                }
            }
            catch (Win32Exception)
            {
                return "Git was not found. Install Git and make sure it is available on the PATH.";
            }
        }
    }
}
