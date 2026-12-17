using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.UIKit
{
    /// <summary>
    /// Shows one screen at a time and remembers where the player came from, so Options can offer a Back button that
    /// returns to the main menu or to the pause menu. Wire <see cref="Push"/>, <see cref="Pop"/> and <see cref="Replace"/>
    /// to button events of the screens.
    /// </summary>
    [AddComponentMenu("Studio/UI/Screen Switcher")]
    public sealed class StudioScreenSwitcher : MonoBehaviour
    {
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("The name used to open the screen, for example MainMenu.")]
            public string Name;

            public StudioScreenController Screen;
        }

        [SerializeField]
        private List<Entry> _screens = new List<Entry>();

        [Tooltip("The screen shown when the scene starts. Empty: all screens stay as they are.")]
        [SerializeField]
        private string _initial;

        private readonly ScreenNavigator _navigator = new ScreenNavigator();

        /// <summary>The name of the screen on top.</summary>
        public string Current => _navigator.Current;

        public bool CanGoBack => _navigator.CanGoBack;

        /// <summary>Opens a screen on top of the current one.</summary>
        public void Push(string screenName) => _navigator.Push(screenName);

        /// <summary>Goes back to the previous screen.</summary>
        public void Pop() => _navigator.Pop();

        /// <summary>Swaps the current screen for another one without keeping the old one in the history.</summary>
        public void Replace(string screenName) => _navigator.Replace(screenName);

        private void Awake()
        {
            _navigator.Changed += OnChanged;
        }

        private void OnDestroy()
        {
            _navigator.Changed -= OnChanged;
        }

        private void Start()
        {
            // Every screen is hidden first so only the initial one shows. Controllers enable before Start runs.
            foreach (var entry in _screens)
            {
                if (entry.Screen != null)
                {
                    entry.Screen.Hide();
                }
            }

            if (!string.IsNullOrEmpty(_initial))
            {
                _navigator.Reset(_initial);
            }
        }

        private void OnChanged(string from, string to)
        {
            SetVisible(from, false);
            SetVisible(to, true);
        }

        private void SetVisible(string screenName, bool visible)
        {
            if (string.IsNullOrEmpty(screenName))
            {
                return;
            }

            foreach (var entry in _screens)
            {
                if (entry.Name == screenName && entry.Screen != null)
                {
                    if (visible)
                    {
                        entry.Screen.Show();
                    }
                    else
                    {
                        entry.Screen.Hide();
                    }

                    return;
                }
            }

            Debug.LogWarning($"Screen Switcher: there is no screen named '{screenName}'.", this);
        }
    }
}
