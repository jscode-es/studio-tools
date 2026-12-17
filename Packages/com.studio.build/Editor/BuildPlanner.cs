using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>
    /// Turns a profile into a <see cref="BuildPlan"/>: validates it, resolves scenes and defines, and picks
    /// an output folder that does not exist yet, so a build never overwrites an earlier one.
    /// </summary>
    public static class BuildPlanner
    {
        private const string FallbackFileName = "Game";
        private const int MaxUniqueSuffix = 999;

        public static BuildPlanResult Create(BuildPlanInput input)
        {
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            if (input.Profile == null)
            {
                throw new ArgumentException("A profile is required.", nameof(input));
            }

            var errors = new List<string>();
            var profile = input.Profile;

            if (!BuildVersion.TryParse(input.Version, out var version))
            {
                errors.Add($"The version '{input.Version}' is not a number like 1.2.3. Set it in Project Settings > Player.");
            }

            if (input.BuildNumber < 1)
            {
                errors.Add("The build number must be 1 or higher.");
            }

            if (!TryNormalizeOutputRoot(input.OutputRoot, out var outputRoot))
            {
                errors.Add($"The output folder '{input.OutputRoot}' must be a relative folder inside the project, without '..'.");
            }

            var scenes = ResolveScenes(input, errors);
            var defines = ParseDefines(profile.ScriptingDefines, errors);

            if (errors.Count > 0)
            {
                return BuildPlanResult.Failure(errors);
            }

            var projectRoot = (input.ProjectRoot ?? string.Empty).Replace('\\', '/').TrimEnd('/');
            var pathExists = input.PathExists ?? (_ => false);
            var versionText = version.ToString();
            var folderName = string.Format(
                CultureInfo.InvariantCulture, "{0}-b{1}", versionText, input.BuildNumber);

            var baseDirectory = $"{projectRoot}/{outputRoot}/{StudioBuildPlatforms.FolderName(profile.Platform)}/{folderName}";
            if (!TryPickFreeDirectory(baseDirectory, pathExists, out var directory))
            {
                return BuildPlanResult.Failure(new[]
                {
                    $"Could not find a free output folder next to '{baseDirectory}'. Clean up old builds.",
                });
            }

            var location = StudioBuildPlatforms.OutputIsFolder(profile.Platform)
                ? directory
                : $"{directory}/{SanitizeFileName(input.ProductName)}{StudioBuildPlatforms.OutputExtension(profile.Platform, input.AndroidAppBundle)}";

            return BuildPlanResult.Success(new BuildPlan(
                profile.Name,
                profile.Platform,
                versionText,
                input.BuildNumber,
                directory,
                location,
                scenes,
                defines,
                profile.DevelopmentBuild,
                profile.ScriptDebugging));
        }

        /// <summary>Letters, digits, '_' and '-' are kept; anything else becomes '_'. Falls back to "Game".</summary>
        public static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return FallbackFileName;
            }

            var builder = new StringBuilder();
            foreach (var character in name.Trim())
            {
                var keep = (character >= 'a' && character <= 'z')
                           || (character >= 'A' && character <= 'Z')
                           || (character >= '0' && character <= '9')
                           || character == '_'
                           || character == '-';
                var next = keep ? character : '_';
                if (next == '_' && builder.Length > 0 && builder[builder.Length - 1] == '_')
                {
                    continue;
                }

                builder.Append(next);
            }

            var result = builder.ToString().Trim('_');
            return result.Length == 0 ? FallbackFileName : result;
        }

        /// <summary>
        /// Splits "A;B C,D" into defines. Each must be an identifier (letters, digits, '_', not starting with a digit).
        /// Duplicates are removed, keeping the first.
        /// </summary>
        public static List<string> ParseDefines(string text, List<string> errors)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(text))
            {
                return result;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var token in text.Split(new[] { ';', ',', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!IsIdentifier(token))
                {
                    errors?.Add($"'{token}' is not a valid scripting define. Use letters, digits and '_', not starting with a digit.");
                    continue;
                }

                if (seen.Add(token))
                {
                    result.Add(token);
                }
            }

            return result;
        }

        private static bool IsIdentifier(string token)
        {
            if (token.Length == 0 || (token[0] >= '0' && token[0] <= '9'))
            {
                return false;
            }

            foreach (var character in token)
            {
                var valid = (character >= 'a' && character <= 'z')
                            || (character >= 'A' && character <= 'Z')
                            || (character >= '0' && character <= '9')
                            || character == '_';
                if (!valid)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool TryNormalizeOutputRoot(string text, out string normalized)
        {
            normalized = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            var path = text.Trim().Replace('\\', '/').Trim('/');
            if (path.Length == 0 || text.Trim().StartsWith("/", StringComparison.Ordinal) || text.Trim().StartsWith("\\", StringComparison.Ordinal))
            {
                return false;
            }

            foreach (var segment in path.Split('/'))
            {
                if (segment.Length == 0 || segment == ".." || segment == "." || segment.IndexOf(':') >= 0)
                {
                    return false;
                }
            }

            normalized = path;
            return true;
        }

        private static List<string> ResolveScenes(BuildPlanInput input, List<string> errors)
        {
            var scenes = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var profile = input.Profile;
            var errorsBefore = errors.Count;

            IEnumerable<string> source = profile.UseBuildSettingsScenes
                ? input.BuildSettingsScenes ?? Array.Empty<string>()
                : profile.Scenes;

            foreach (var entry in source)
            {
                var path = (entry ?? string.Empty).Trim().Replace('\\', '/');
                if (path.Length == 0 || !seen.Add(path))
                {
                    continue;
                }

                if (!profile.UseBuildSettingsScenes)
                {
                    if (!path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                    {
                        errors.Add($"'{path}' is not a scene (.unity).");
                        continue;
                    }

                    if (input.SceneExists != null && !input.SceneExists(path))
                    {
                        errors.Add($"The scene '{path}' does not exist.");
                        continue;
                    }
                }

                scenes.Add(path);
            }

            if (scenes.Count == 0 && errors.Count == errorsBefore)
            {
                errors.Add(profile.UseBuildSettingsScenes
                    ? "There are no scenes to build. Enable at least one scene in the Build Settings."
                    : "There are no scenes to build. Add scenes to the profile or use the Build Settings scenes.");
            }

            return scenes;
        }

        private static bool TryPickFreeDirectory(string baseDirectory, Func<string, bool> pathExists, out string directory)
        {
            if (!pathExists(baseDirectory))
            {
                directory = baseDirectory;
                return true;
            }

            for (var suffix = 2; suffix <= MaxUniqueSuffix; suffix++)
            {
                var candidate = baseDirectory + "-" + suffix.ToString(CultureInfo.InvariantCulture);
                if (!pathExists(candidate))
                {
                    directory = candidate;
                    return true;
                }
            }

            directory = null;
            return false;
        }
    }
}
