using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Studio.Runtime.UIKit
{
    /// <summary>
    /// Common things a menu button does, as methods a <see cref="UnityEngine.Events.UnityEvent"/> can call from the Inspector.
    /// </summary>
    [AddComponentMenu("Studio/UI/Screen Actions")]
    public sealed class StudioScreenActions : MonoBehaviour
    {
        /// <summary>Quits the game. In the Editor it stops Play Mode.</summary>
        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Loads a scene by name. It must be in the Build Settings.</summary>
        public void LoadScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogWarning("Screen Actions: the scene name is empty.", this);
                return;
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        /// <summary>Reloads the current scene.</summary>
        public void ReloadScene()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Opens a web page. Only http and https addresses are opened.</summary>
        public void OpenUrl(string url)
        {
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                Application.OpenURL(uri.AbsoluteUri);
            }
            else
            {
                Debug.LogWarning($"Screen Actions: '{url}' is not an http or https address.", this);
            }
        }
    }
}
