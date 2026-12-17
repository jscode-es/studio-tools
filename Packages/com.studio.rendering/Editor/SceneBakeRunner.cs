using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>
    /// Bakes several scenes one after another in the background of the editor: it opens a scene, starts the asynchronous
    /// bake (<see cref="Lightmapping.BakeAsync"/>, which also bakes the light probes and reflection probes), waits for it
    /// without blocking, saves the scene and moves on. It does one small step per editor tick, so the editor stays usable.
    /// </summary>
    public static class SceneBakeRunner
    {
        private enum Phase
        {
            Idle,
            Open,
            Start,
            Wait,
            Finish
        }

        private static BakePlan s_plan;
        private static Phase s_phase = Phase.Idle;
        private static bool s_cancelRequested;

        /// <summary>Raised whenever the queue or its progress changes.</summary>
        public static event Action Changed;

        public static bool IsRunning => s_phase != Phase.Idle;

        /// <summary>The queue of the current or the last bake. Null before the first one.</summary>
        public static BakePlan Plan => s_plan;

        /// <summary>Progress of the scene being baked, from 0 to 1.</summary>
        public static float CurrentSceneProgress => Lightmapping.isRunning ? Lightmapping.buildProgress : 0f;

        public static bool TryStart(IEnumerable<string> scenePaths, out string message)
        {
            if (IsRunning)
            {
                message = "A bake is already running.";
                return false;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                message = "Leave Play mode before baking.";
                return false;
            }

            var plan = new BakePlan(scenePaths);
            if (plan.Items.Count == 0)
            {
                message = "Add at least one scene to the queue.";
                return false;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                message = "Cancelled: the open scenes have unsaved changes.";
                return false;
            }

            s_plan = plan;
            s_cancelRequested = false;
            s_phase = Phase.Open;
            EditorApplication.update += Tick;
            message = "Baking " + plan.Items.Count + " scene(s).";
            RaiseChanged();
            return true;
        }

        /// <summary>Stops the bake that is running and skips the scenes that have not started.</summary>
        public static void Cancel()
        {
            if (!IsRunning)
            {
                return;
            }

            s_cancelRequested = true;
            s_plan.SkipWaiting("Cancelled.");
            if (Lightmapping.isRunning)
            {
                Lightmapping.Cancel();
            }

            RaiseChanged();
        }

        private static void Tick()
        {
            switch (s_phase)
            {
                case Phase.Open:
                    OpenNext();
                    break;
                case Phase.Start:
                    StartBake();
                    break;
                case Phase.Wait:
                    if (Lightmapping.isRunning)
                    {
                        RaiseChanged();
                    }
                    else
                    {
                        s_phase = Phase.Finish;
                    }

                    break;
                case Phase.Finish:
                    FinishScene();
                    break;
            }
        }

        private static void OpenNext()
        {
            var item = s_plan.Next;
            if (item == null || s_cancelRequested)
            {
                Complete();
                return;
            }

            item.State = BakeItemState.Baking;
            if (!File.Exists(item.ScenePath))
            {
                Fail(item, "The scene file does not exist.");
                return;
            }

            EditorSceneManager.OpenScene(item.ScenePath, OpenSceneMode.Single);
            s_phase = Phase.Start;
            RaiseChanged();
        }

        private static void StartBake()
        {
            var item = s_plan.Current;
            if (s_cancelRequested)
            {
                if (item != null)
                {
                    item.State = BakeItemState.Skipped;
                    item.Message = "Cancelled.";
                }

                Complete();
                return;
            }

            if (!Lightmapping.TryGetLightingSettings(out var settings) || settings == null)
            {
                Fail(item, "The scene has no Lighting Settings asset. Create one in the Lighting window.");
                return;
            }

            // Unity marks LightingSettings.autoGenerate obsolete ("Auto Generate lighting is no longer supported") and names no
            // replacement. Older 6000.x editors can still have it on, and then the bake would start on its own, so the check
            // stays and only the warning is silenced.
#pragma warning disable CS0618
            var autoGenerate = settings.autoGenerate;
#pragma warning restore CS0618
            if (autoGenerate)
            {
                Fail(item, "Auto Generate is on in the scene's Lighting Settings. Turn it off: the asynchronous bake only runs on demand.");
                return;
            }

            if (!Lightmapping.BakeAsync())
            {
                Fail(item, "Unity could not start the bake. Check the Console.");
                return;
            }

            s_phase = Phase.Wait;
            RaiseChanged();
        }

        private static void FinishScene()
        {
            var item = s_plan.Current;
            if (item == null)
            {
                Complete();
                return;
            }

            if (s_cancelRequested)
            {
                item.State = BakeItemState.Skipped;
                item.Message = "Cancelled.";
                Complete();
                return;
            }

            if (EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()))
            {
                item.State = BakeItemState.Done;
            }
            else
            {
                item.State = BakeItemState.Failed;
                item.Message = "Baked, but the scene could not be saved.";
            }

            s_phase = Phase.Open;
            RaiseChanged();
        }

        private static void Fail(BakeItem item, string message)
        {
            if (item != null)
            {
                item.State = BakeItemState.Failed;
                item.Message = message;
            }

            s_phase = Phase.Open;
            RaiseChanged();
        }

        private static void Complete()
        {
            EditorApplication.update -= Tick;
            s_phase = Phase.Idle;
            s_cancelRequested = false;
            RaiseChanged();
        }

        private static void RaiseChanged()
        {
            Changed?.Invoke();
        }
    }
}
