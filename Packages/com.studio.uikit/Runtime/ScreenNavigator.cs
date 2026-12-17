using System;
using System.Collections.Generic;

namespace Studio.Runtime.UIKit
{
    /// <summary>
    /// A stack of screen names: Main menu, then Options on top of it, and Back returns to the menu.
    /// Pure logic; <see cref="StudioScreenSwitcher"/> shows and hides the real screens when it changes.
    /// </summary>
    public sealed class ScreenNavigator
    {
        private readonly List<string> _stack = new List<string>();

        /// <summary>Raised after every change with the screen that was on top (or null) and the one that is now (or null).</summary>
        public event Action<string, string> Changed;

        /// <summary>The screen on top, or null when there is none.</summary>
        public string Current => _stack.Count == 0 ? null : _stack[_stack.Count - 1];

        public int Depth => _stack.Count;

        public bool CanGoBack => _stack.Count > 1;

        /// <summary>Opens a screen on top of the current one. Empty names and the screen already on top are ignored.</summary>
        public void Push(string name)
        {
            if (string.IsNullOrEmpty(name) || name == Current)
            {
                return;
            }

            var previous = Current;
            _stack.Add(name);
            Changed?.Invoke(previous, name);
        }

        /// <summary>Goes back to the previous screen. Returns false when there is nothing to go back to.</summary>
        public bool Pop()
        {
            if (!CanGoBack)
            {
                return false;
            }

            var previous = Current;
            _stack.RemoveAt(_stack.Count - 1);
            Changed?.Invoke(previous, Current);
            return true;
        }

        /// <summary>Swaps the screen on top for another one, without growing the stack.</summary>
        public void Replace(string name)
        {
            if (string.IsNullOrEmpty(name) || name == Current)
            {
                return;
            }

            var previous = Current;
            if (_stack.Count > 0)
            {
                _stack.RemoveAt(_stack.Count - 1);
            }

            _stack.Add(name);
            Changed?.Invoke(previous, name);
        }

        /// <summary>Forgets the history and shows only this screen.</summary>
        public void Reset(string name)
        {
            var previous = Current;
            _stack.Clear();

            if (!string.IsNullOrEmpty(name))
            {
                _stack.Add(name);
            }

            if (previous != Current)
            {
                Changed?.Invoke(previous, Current);
            }
        }
    }
}
