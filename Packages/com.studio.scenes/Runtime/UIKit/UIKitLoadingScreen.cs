using System.Collections;
using Studio.Runtime.UIKit;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Runtime.SceneLoading.UIKit
{
    /// <summary>
    /// Shows a UI Kit screen while scenes load, in place of the default fade. Put it on the object of a screen made from the
    /// UI Kit "Loading" template (it has a progress bar named <c>loading-bar</c> and a label named <c>loading-hint</c>) in the
    /// Bootstrap scene. Only exists when the Studio UI Kit package is installed.
    /// </summary>
    [RequireComponent(typeof(StudioScreenController))]
    [AddComponentMenu("Studio/Scenes/UI Kit Loading Screen")]
    public sealed class UIKitLoadingScreen : MonoBehaviour, ISceneTransition
    {
        [Tooltip("Name of the progress bar in the screen. It goes from 0 to 100.")]
        [SerializeField]
        private string _barElement = "loading-bar";

        [Tooltip("Name of the label that shows what is being loaded. Empty to leave the label as it is.")]
        [SerializeField]
        private string _hintElement = "loading-hint";

        [Tooltip("Seconds the screen stays up after the last scene is ready, so it does not flash by.")]
        [Min(0f)]
        [SerializeField]
        private float _holdSeconds = 0.1f;

        private StudioScreenController _screen;

        private void OnEnable()
        {
            _screen = GetComponent<StudioScreenController>();
            StudioScenes.Transition = this;
        }

        private void OnDisable()
        {
            if (ReferenceEquals(StudioScenes.Transition, this))
            {
                StudioScenes.Transition = null;
            }
        }

        public IEnumerator Show(float seconds)
        {
            SetProgress(0f, string.Empty);
            _screen.Show();
            yield return null;
        }

        public IEnumerator Hide(float seconds)
        {
            var elapsed = 0f;
            while (elapsed < _holdSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            _screen.Hide();
        }

        public void SetProgress(float progress, string message)
        {
            var bar = string.IsNullOrEmpty(_barElement) ? null : _screen.Find<ProgressBar>(_barElement);
            if (bar != null)
            {
                bar.value = Mathf.Clamp01(progress) * 100f;
            }

            if (!string.IsNullOrEmpty(_hintElement) && !string.IsNullOrEmpty(message))
            {
                var hint = _screen.Find<Label>(_hintElement);
                if (hint != null)
                {
                    hint.text = message;
                }
            }
        }
    }
}
