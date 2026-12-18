#if UNITY_EDITOR || DEBUG
using UnityEngine;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>
    /// Decides whether an IMGUI key event is the key that opens and closes the console. Besides the key code it accepts
    /// the typed character for the default key: IMGUI reports the key left of '1' as <see cref="KeyCode.BackQuote"/> on
    /// a US keyboard, but other layouts (the 'º' key of a Spanish keyboard) and remote or virtual keyboards can send
    /// only the character, with no key code.
    /// </summary>
    public static class ConsoleToggleKey
    {
        /// <summary>True when the event (its key code and typed character) is the toggle key.</summary>
        public static bool Matches(KeyCode toggleKey, KeyCode eventKey, char character)
        {
            if (toggleKey == KeyCode.None)
            {
                return false;
            }

            if (eventKey == toggleKey)
            {
                return true;
            }

            return toggleKey == KeyCode.BackQuote && eventKey == KeyCode.None && IsBackQuoteCharacter(character);
        }

        private static bool IsBackQuoteCharacter(char character)
        {
            return character == '\u00BA' || character == '`';
        }
    }
}
#endif
