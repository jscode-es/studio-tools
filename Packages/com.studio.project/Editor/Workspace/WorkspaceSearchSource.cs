using System.Collections.Generic;
using Studio.Editor.Core;
using UnityEditor;

namespace Studio.Editor.Modules.Workspace
{
    /// <summary>Lets the Studio search open any scene of the project and any favorite asset.</summary>
    public sealed class WorkspaceSearchSource : IStudioSearchSource
    {
        private const string ScenePrefix = "scene:";
        private const string FavoritePrefix = "favorite:";

        public IEnumerable<StudioSearchEntry> GetEntries()
        {
            foreach (var path in WorkspaceScenes.AllScenePaths())
            {
                yield return new StudioSearchEntry(
                    StudioSearchKind.Command,
                    ScenePrefix + path,
                    "Open scene: " + WorkspaceSceneFilter.NameOf(path),
                    path,
                    "scene level map open");
            }

            foreach (var guid in WorkspaceUserData.instance.FavoriteGuids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path))
                {
                    continue;
                }

                yield return new StudioSearchEntry(
                    StudioSearchKind.Command,
                    FavoritePrefix + path,
                    "Favorite: " + WorkspaceSceneFilter.NameOf(path),
                    path,
                    "favorite asset ping");
            }
        }

        public bool Execute(StudioSearchEntry entry)
        {
            if (entry.Id.StartsWith(ScenePrefix, System.StringComparison.Ordinal))
            {
                return WorkspaceScenes.Open(entry.Id.Substring(ScenePrefix.Length), false);
            }

            if (entry.Id.StartsWith(FavoritePrefix, System.StringComparison.Ordinal))
            {
                return WorkspaceScenes.OpenAsset(entry.Id.Substring(FavoritePrefix.Length));
            }

            return false;
        }
    }
}
