using System.Collections;

namespace Studio.Runtime.SceneLoading
{
    /// <summary>
    /// What the scene loader shows while it loads: a fade, a loading screen... The loader calls <see cref="Show"/> before it
    /// touches any scene, reports progress while it works and calls <see cref="Hide"/> when the new scenes are ready.
    /// </summary>
    public interface ISceneTransition
    {
        /// <summary>Covers the screen. The loader waits until the coroutine ends before it starts loading.</summary>
        IEnumerator Show(float seconds);

        /// <summary>Shows the new scenes again. The loader waits until the coroutine ends before it finishes.</summary>
        IEnumerator Hide(float seconds);

        /// <summary>Progress from 0 to 1 and a short message (it may be empty).</summary>
        void SetProgress(float progress, string message);
    }
}
