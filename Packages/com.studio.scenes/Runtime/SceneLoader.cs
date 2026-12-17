using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Studio.Runtime.SceneLoading
{
    /// <summary>Runs one load at a time. Created by <see cref="StudioScenes"/>; nothing needs to reference it.</summary>
    internal sealed class SceneLoader : MonoBehaviour
    {
        private FadeTransition _fade;
        private bool _loading;

        public bool IsLoading => _loading;

        public bool Begin(string id, string main, IReadOnlyList<string> additive, bool reload)
        {
            if (_loading)
            {
                Debug.LogWarning("[Studio Scenes] A load is already running; '" + id + "' was ignored.");
                return false;
            }

            var settings = StudioScenes.Settings;
            var persistent = settings == null ? new List<string>() : settings.AllPersistentScenes();
            persistent.AddRange(StudioScenes.KeptScenes);
            var loaded = LoadedPaths();
            var plan = SceneLoadPlan.Build(loaded, main, additive, persistent, reload);

            for (var i = 0; i < plan.Load.Count; i++)
            {
                if (SceneUtility.GetBuildIndexByScenePath(plan.Load[i]) < 0)
                {
                    StudioScenes.RaiseFailed(id, "The scene '" + plan.Load[i] + "' is not in the Build Settings. Use Sync Build Settings in the Scenes window.");
                    return false;
                }
            }

            StartCoroutine(Run(id, plan, settings));
            return true;
        }

        private IEnumerator Run(string id, SceneLoadPlan plan, SceneLoaderSettings settings)
        {
            _loading = true;
            var fadeSeconds = settings == null ? 0.35f : settings.FadeSeconds;
            var minimum = settings == null ? 0f : settings.MinimumLoadSeconds;
            var transition = StudioScenes.Transition ?? DefaultTransition();
            var started = Time.realtimeSinceStartup;

            StudioScenes.RaiseStarted(id);
            yield return transition.Show(fadeSeconds);
            Report(transition, 0f, string.Empty);

            var total = plan.StepCount;
            var done = 0;

            for (var i = 0; i < plan.UnloadFirst.Count; i++)
            {
                yield return Unload(plan.UnloadFirst[i], transition, done, total);
                done++;
            }

            for (var i = 0; i < plan.Load.Count; i++)
            {
                var path = plan.Load[i];
                var operation = SceneManager.LoadSceneAsync(path, new LoadSceneParameters(LoadSceneMode.Additive));
                if (operation == null)
                {
                    StudioScenes.RaiseFailed(id, "Unity could not start loading '" + path + "'.");
                    yield return transition.Hide(fadeSeconds);
                    _loading = false;
                    yield break;
                }

                var message = "Loading " + Path.GetFileNameWithoutExtension(path);
                while (!operation.isDone)
                {
                    Report(transition, LoadProgress.Overall(done, LoadProgress.Normalize(operation.progress), total), message);
                    yield return null;
                }

                done++;
            }

            var mainScene = SceneManager.GetSceneByPath(plan.Main);
            if (mainScene.IsValid() && mainScene.isLoaded)
            {
                SceneManager.SetActiveScene(mainScene);
            }

            for (var i = 0; i < plan.UnloadAfter.Count; i++)
            {
                yield return Unload(plan.UnloadAfter[i], transition, done, total);
                done++;
            }

            while (Time.realtimeSinceStartup - started < minimum)
            {
                yield return null;
            }

            Report(transition, 1f, string.Empty);
            yield return transition.Hide(fadeSeconds);
            _loading = false;
            StudioScenes.RaiseCompleted(id);
        }

        private static IEnumerator Unload(string path, ISceneTransition transition, int done, int total)
        {
            var scene = SceneManager.GetSceneByPath(path);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                yield break;
            }

            var operation = SceneManager.UnloadSceneAsync(scene);
            if (operation == null)
            {
                Debug.LogWarning("[Studio Scenes] Unity could not unload '" + path + "'. Keep a persistent scene such as the Bootstrap scene loaded.");
                yield break;
            }

            var message = "Unloading " + Path.GetFileNameWithoutExtension(path);
            while (!operation.isDone)
            {
                Report(transition, LoadProgress.Overall(done, LoadProgress.Normalize(operation.progress), total), message);
                yield return null;
            }
        }

        private static void Report(ISceneTransition transition, float progress, string message)
        {
            transition.SetProgress(progress, message);
            StudioScenes.RaiseProgress(progress);
        }

        private static List<string> LoadedPaths()
        {
            var result = new List<string>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && !string.IsNullOrEmpty(scene.path))
                {
                    result.Add(scene.path);
                }
            }

            return result;
        }

        private ISceneTransition DefaultTransition()
        {
            if (_fade == null)
            {
                _fade = gameObject.AddComponent<FadeTransition>();
            }

            return _fade;
        }
    }
}
