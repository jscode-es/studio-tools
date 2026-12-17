using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.SceneLoading
{
    /// <summary>
    /// The scene checks as plain functions of a <see cref="SceneSnapshot"/>: groups without a main scene, scenes that are
    /// missing from the project or from the Build Settings, duplicate group ids, a Bootstrap scene that is not first and
    /// entries of the Build Settings that point nowhere. It touches no Unity asset, so it can be tested without a project.
    /// </summary>
    public static class SceneValidator
    {
        public static SceneReport Analyze(SceneSnapshot snapshot, SceneRules rules)
        {
            var findings = new List<SceneFinding>();
            var existing = new HashSet<string>(snapshot.ExistingScenes, StringComparer.Ordinal);
            var enabled = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < snapshot.Build.Count; i++)
            {
                if (snapshot.Build[i].Enabled)
                {
                    enabled.Add(snapshot.Build[i].Path);
                }
            }

            var used = new HashSet<string>(StringComparer.Ordinal);

            CheckGroups(snapshot, existing, enabled, used, findings);
            CheckPersistent(snapshot, existing, enabled, used, findings);
            CheckBuild(snapshot, existing, findings);

            if (rules.ReportUngroupedScenes)
            {
                for (var i = 0; i < snapshot.ExistingScenes.Count; i++)
                {
                    var path = snapshot.ExistingScenes[i];
                    if (!used.Contains(path))
                    {
                        findings.Add(new SceneFinding(
                            SceneRule.SceneInNoGroup,
                            SceneSeverity.Info,
                            "'" + path + "' is not used by any scene group, the Bootstrap scene or the persistent scenes.",
                            path));
                    }
                }
            }

            findings.Sort(Compare);
            return new SceneReport(findings, snapshot.ExistingScenes.Count, snapshot.Groups.Count);
        }

        private static void CheckGroups(SceneSnapshot snapshot, HashSet<string> existing, HashSet<string> enabled, HashSet<string> used, List<SceneFinding> findings)
        {
            var ids = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < snapshot.Groups.Count; i++)
            {
                var group = snapshot.Groups[i];

                if (string.IsNullOrEmpty(group.Main))
                {
                    findings.Add(new SceneFinding(
                        SceneRule.GroupWithoutMain,
                        SceneSeverity.Error,
                        "The group '" + group.Name + "' has no main scene, so it cannot be loaded.",
                        group.Name));
                }

                if (!IsValidId(group.Id))
                {
                    findings.Add(new SceneFinding(
                        SceneRule.GroupBadId,
                        SceneSeverity.Warning,
                        "The id '" + group.Id + "' of the group '" + group.Name + "' has characters other than letters, numbers, '-' and '_'. The Debug Console cannot load it by name.",
                        group.Name));
                }

                if (ids.TryGetValue(group.Id, out var other))
                {
                    findings.Add(new SceneFinding(
                        SceneRule.DuplicateGroupId,
                        SceneSeverity.Error,
                        "The groups '" + other + "' and '" + group.Name + "' share the id '" + group.Id + "'. Only the first one can be loaded by name.",
                        group.Name));
                }
                else
                {
                    ids[group.Id] = group.Name;
                }

                var seen = new HashSet<string>(StringComparer.Ordinal);
                var paths = new List<string>();
                if (!string.IsNullOrEmpty(group.Main))
                {
                    paths.Add(group.Main);
                }

                paths.AddRange(group.Additive);
                for (var p = 0; p < paths.Count; p++)
                {
                    var path = paths[p];
                    if (string.IsNullOrEmpty(path))
                    {
                        continue;
                    }

                    if (!seen.Add(path))
                    {
                        findings.Add(new SceneFinding(
                            SceneRule.DuplicateSceneInGroup,
                            SceneSeverity.Warning,
                            "The group '" + group.Name + "' lists '" + path + "' more than once.",
                            group.Name));
                        continue;
                    }

                    used.Add(path);
                    CheckReference(path, "group '" + group.Name + "'", group.Name, existing, enabled, findings);
                }
            }
        }

        private static void CheckPersistent(SceneSnapshot snapshot, HashSet<string> existing, HashSet<string> enabled, HashSet<string> used, List<SceneFinding> findings)
        {
            var paths = new List<string>();
            if (!string.IsNullOrEmpty(snapshot.Bootstrap))
            {
                paths.Add(snapshot.Bootstrap);
            }

            for (var i = 0; i < snapshot.Persistent.Count; i++)
            {
                if (!string.IsNullOrEmpty(snapshot.Persistent[i]) && !paths.Contains(snapshot.Persistent[i]))
                {
                    paths.Add(snapshot.Persistent[i]);
                }
            }

            for (var i = 0; i < paths.Count; i++)
            {
                used.Add(paths[i]);
                var owner = i == 0 && !string.IsNullOrEmpty(snapshot.Bootstrap) ? "the Bootstrap scene" : "the persistent scenes";
                CheckReference(paths[i], owner, paths[i], existing, enabled, findings);
            }

            if (!string.IsNullOrEmpty(snapshot.Bootstrap) && existing.Contains(snapshot.Bootstrap) && enabled.Contains(snapshot.Bootstrap)
                && (snapshot.Build.Count == 0 || snapshot.Build[0].Path != snapshot.Bootstrap))
            {
                findings.Add(new SceneFinding(
                    SceneRule.BootstrapNotFirst,
                    SceneSeverity.Warning,
                    "The Bootstrap scene is not the first scene of the Build Settings, so a build will not start with it.",
                    snapshot.Bootstrap));
            }

            if (!string.IsNullOrEmpty(snapshot.Bootstrap) && snapshot.Groups.Count > 0 && string.IsNullOrEmpty(snapshot.StartGroupId))
            {
                findings.Add(new SceneFinding(
                    SceneRule.NoStartGroup,
                    SceneSeverity.Info,
                    "No start group is set in the Scene Loader settings. The Bootstrap scene needs one on its Scene Bootstrap component, or it loads nothing.",
                    snapshot.Bootstrap));
            }
        }

        private static void CheckBuild(SceneSnapshot snapshot, HashSet<string> existing, List<SceneFinding> findings)
        {
            for (var i = 0; i < snapshot.Build.Count; i++)
            {
                if (!existing.Contains(snapshot.Build[i].Path))
                {
                    findings.Add(new SceneFinding(
                        SceneRule.BuildEntryFileMissing,
                        SceneSeverity.Warning,
                        "The Build Settings list '" + snapshot.Build[i].Path + "', but that scene no longer exists. Remove it from the list.",
                        snapshot.Build[i].Path));
                }
            }
        }

        private static void CheckReference(string path, string owner, string location, HashSet<string> existing, HashSet<string> enabled, List<SceneFinding> findings)
        {
            if (!existing.Contains(path))
            {
                findings.Add(new SceneFinding(
                    SceneRule.SceneFileMissing,
                    SceneSeverity.Error,
                    "The scene '" + path + "' used by " + owner + " does not exist in the project. It was moved, renamed or deleted.",
                    location));
            }
            else if (!enabled.Contains(path))
            {
                findings.Add(new SceneFinding(
                    SceneRule.SceneNotInBuild,
                    SceneSeverity.Error,
                    "The scene '" + path + "' used by " + owner + " is not enabled in the Build Settings, so a build cannot load it. Use Sync Build Settings.",
                    location));
            }
        }

        /// <summary>An id is a short name: letters, numbers, '-' and '_'.</summary>
        public static bool IsValidId(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return false;
            }

            for (var i = 0; i < id.Length; i++)
            {
                var c = id[i];
                var ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_';
                if (!ok)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>A group id from a name: letters, numbers, '-' and '_' stay; other characters become '-'.</summary>
        public static string IdFromName(string name)
        {
            var builder = new System.Text.StringBuilder();
            for (var i = 0; i < name.Length; i++)
            {
                var c = name[i];
                var ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_';
                builder.Append(ok ? c : '-');
            }

            return builder.ToString().Trim('-');
        }

        private static int Compare(SceneFinding a, SceneFinding b)
        {
            var bySeverity = a.Severity.CompareTo(b.Severity);
            if (bySeverity != 0)
            {
                return bySeverity;
            }

            var byRule = a.Rule.CompareTo(b.Rule);
            return byRule != 0 ? byRule : string.CompareOrdinal(a.Message, b.Message);
        }
    }
}
