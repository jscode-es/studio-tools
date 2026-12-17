using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.Workspace
{
    /// <summary>The Workspace rules the whole team shares. Stored in <c>ProjectSettings/StudioWorkspace.asset</c>.</summary>
    [FilePath("ProjectSettings/StudioWorkspace.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class WorkspaceSettings : ScriptableSingleton<WorkspaceSettings>
    {
        [SerializeField]
        private bool _decorateHierarchy = true;

        [SerializeField]
        private bool _separators = true;

        [SerializeField]
        private Color _separatorColor = new Color(0.2f, 0.23f, 0.29f, 1f);

        [SerializeField]
        private List<WorkspaceRule> _rules = WorkspaceDefaults.Rules();

        public bool DecorateHierarchy => _decorateHierarchy;

        public bool Separators => _separators;

        public Color SeparatorColor => _separatorColor;

        public IReadOnlyList<WorkspaceRule> Rules => _rules;

        public void ResetRules()
        {
            _rules = WorkspaceDefaults.Rules();
            SaveSettings();
        }

        public void SaveSettings() => Save(true);
    }

    /// <summary>What belongs to one person: favorites and recent scenes. Stored in <c>UserSettings/</c>, which is not versioned.</summary>
    [FilePath("UserSettings/StudioWorkspace.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class WorkspaceUserData : ScriptableSingleton<WorkspaceUserData>
    {
        [SerializeField]
        private List<string> _favoriteGuids = new List<string>();

        [SerializeField]
        private List<string> _recentSceneGuids = new List<string>();

        public List<string> FavoriteGuids => _favoriteGuids;

        public List<string> RecentSceneGuids => _recentSceneGuids;

        public bool IsFavorite(string guid) => !string.IsNullOrEmpty(guid) && _favoriteGuids.Contains(guid);

        public void SaveSettings() => Save(true);
    }
}
