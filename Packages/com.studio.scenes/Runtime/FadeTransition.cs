using System.Collections;
using UnityEngine;

namespace Studio.Runtime.SceneLoading
{
    /// <summary>
    /// The default transition: a black fade with a thin progress bar, drawn with IMGUI so it needs no assets, no panel
    /// settings and no other package. Use the UI Kit loading screen when the game needs something nicer.
    /// </summary>
    internal sealed class FadeTransition : MonoBehaviour, ISceneTransition
    {
        private float _alpha;
        private float _progress;
        private string _message = string.Empty;
        private bool _showBar;
        private GUIStyle _style;

        public IEnumerator Show(float seconds)
        {
            _showBar = true;
            _progress = 0f;
            _message = string.Empty;
            yield return Fade(1f, seconds);
        }

        public IEnumerator Hide(float seconds)
        {
            _showBar = false;
            yield return Fade(0f, seconds);
        }

        public void SetProgress(float progress, string message)
        {
            _progress = Mathf.Clamp01(progress);
            _message = message ?? string.Empty;
        }

        private IEnumerator Fade(float target, float seconds)
        {
            if (seconds <= 0f)
            {
                _alpha = target;
                yield break;
            }

            var start = _alpha;
            var elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                _alpha = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / seconds));
                yield return null;
            }

            _alpha = target;
        }

        private void OnGUI()
        {
            if (_alpha <= 0.001f)
            {
                return;
            }

            GUI.depth = -1000;
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, _alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);

            if (_showBar)
            {
                var width = Screen.width * 0.5f;
                var left = (Screen.width - width) * 0.5f;
                var top = Screen.height * 0.85f;
                GUI.color = new Color(1f, 1f, 1f, 0.25f * _alpha);
                GUI.DrawTexture(new Rect(left, top, width, 6f), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, _alpha);
                GUI.DrawTexture(new Rect(left, top, width * _progress, 6f), Texture2D.whiteTexture);

                if (_message.Length > 0)
                {
                    if (_style == null)
                    {
                        _style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
                    }

                    GUI.Label(new Rect(left, top + 10f, width, 24f), _message, _style);
                }
            }

            GUI.color = previous;
        }
    }
}
