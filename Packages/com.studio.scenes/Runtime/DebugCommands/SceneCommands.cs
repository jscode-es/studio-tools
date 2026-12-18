#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using System.Text;
using Studio.Runtime.Diagnostics;
using UnityEngine;
using UnityEngine.Scripting;
using UnityEngine.SceneManagement;

namespace Studio.Runtime.SceneLoading.DebugCommands
{
    /// <summary>
    /// Debug Console commands to see and change the loaded scenes (only present when the Studio Debug Console package is
    /// installed, and only in the Editor and development builds).
    /// </summary>
    internal static class SceneCommands
    {
        [Preserve]
        [StudioCommand("scene", Description = "Lists the loaded scenes, the current group and the groups that can be loaded: scene.")]
        private static string ShowScenes()
        {
            var builder = new StringBuilder();
            builder.Append("Current: ").Append(string.IsNullOrEmpty(StudioScenes.Current) ? "(nothing loaded by Studio)" : StudioScenes.Current)
                .Append(StudioScenes.IsLoading ? " (loading...)" : string.Empty).Append('\n');

            builder.Append("Loaded scenes:\n");
            var active = SceneManager.GetActiveScene();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                builder.Append("  ").Append(scene.path.Length > 0 ? scene.path : scene.name);
                if (scene == active)
                {
                    builder.Append("  [active]");
                }

                if (!scene.isLoaded)
                {
                    builder.Append("  [loading]");
                }

                builder.Append('\n');
            }

            var settings = StudioScenes.Settings;
            if (settings == null)
            {
                builder.Append("No Scene Loader settings asset in Resources: groups are not available.");
            }
            else
            {
                var ids = new List<string>();
                for (var i = 0; i < settings.Groups.Count; i++)
                {
                    if (settings.Groups[i] != null)
                    {
                        ids.Add(settings.Groups[i].Id);
                    }
                }

                builder.Append("Groups: ").Append(ids.Count == 0 ? "(none)" : string.Join(", ", ids));
            }

            return builder.ToString();
        }

        [Preserve]
        [StudioCommand("loadscene", Description = "Loads a scene group by id, or a scene by path or name: loadscene <idOrScene> [reload].")]
        private static string Load(string idOrScene, string option = "")
        {
            if (StudioScenes.IsLoading)
            {
                return "A load is already running.";
            }

            var reload = option.Trim().ToLowerInvariant() == "reload";
            return StudioScenes.Load(idOrScene, reload)
                ? "Loading '" + idOrScene + "'..."
                : "Could not load '" + idOrScene + "'. See the console for the reason.";
        }
    }
}
#endif
