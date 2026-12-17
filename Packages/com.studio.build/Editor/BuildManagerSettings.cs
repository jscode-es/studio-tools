using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>
    /// Per-project Build Manager settings, stored in <c>ProjectSettings/StudioBuildManager.asset</c>
    /// so profiles and the build counter are versioned with the project and shared by the team.
    /// </summary>
    [FilePath("ProjectSettings/StudioBuildManager.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class BuildManagerSettings : ScriptableSingleton<BuildManagerSettings>
    {
        public const string DefaultOutputRoot = "Builds";

        [Tooltip("Folder, relative to the project, where builds are written: <root>/<platform>/<version>-b<number>.")]
        [SerializeField]
        private string _outputRoot = DefaultOutputRoot;

        [Tooltip("Number given to the next build. It advances after every successful build of a profile that auto-increments.")]
        [SerializeField]
        private int _nextBuildNumber = 1;

        [SerializeField]
        private List<StudioBuildProfile> _profiles = CreateDefaultProfiles();

        public string OutputRoot => string.IsNullOrWhiteSpace(_outputRoot) ? DefaultOutputRoot : _outputRoot;

        public int NextBuildNumber => Math.Max(1, _nextBuildNumber);

        public IReadOnlyList<StudioBuildProfile> Profiles => _profiles;

        public StudioBuildProfile FindProfile(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            foreach (var profile in _profiles)
            {
                if (string.Equals(profile.Name.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return profile;
                }
            }

            return null;
        }

        public int IndexOf(StudioBuildProfile profile) => _profiles.IndexOf(profile);

        public StudioBuildProfile AddProfile(StudioBuildProfile profile)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            _profiles.Add(profile);
            SaveSettings();
            return profile;
        }

        public StudioBuildProfile CreateProfile()
        {
            var name = BuildProfileNames.MakeUnique("New profile", ProfileNames());
            return AddProfile(new StudioBuildProfile(name, StudioBuildPlatform.Windows64, true, true));
        }

        public StudioBuildProfile DuplicateProfile(StudioBuildProfile source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            var name = BuildProfileNames.MakeUnique(source.Name + " copy", ProfileNames());
            return AddProfile(source.CloneAs(name));
        }

        public void RemoveProfile(StudioBuildProfile profile)
        {
            if (_profiles.Remove(profile))
            {
                SaveSettings();
            }
        }

        /// <summary>Records that <paramref name="builtNumber"/> was used so the next build gets a higher one.</summary>
        public void CommitBuildNumber(int builtNumber)
        {
            _nextBuildNumber = Math.Max(NextBuildNumber, builtNumber + 1);
            SaveSettings();
        }

        public void SaveSettings()
        {
            Save(true);
        }

        private IEnumerable<string> ProfileNames()
        {
            foreach (var profile in _profiles)
            {
                yield return profile.Name;
            }
        }

        private static List<StudioBuildProfile> CreateDefaultProfiles()
        {
            return new List<StudioBuildProfile>
            {
                new StudioBuildProfile("Windows Dev", StudioBuildPlatform.Windows64, true, false),
                new StudioBuildProfile("Windows Release", StudioBuildPlatform.Windows64, false, true),
            };
        }
    }
}
