using UnityEngine;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>
    /// Settings of the Debug Console. The console works without this asset (with these defaults); create it from
    /// <b>Studio &gt; QA and Debug &gt; Debug Console</b> to change them. It is loaded from a Resources folder.
    /// The asset and this class are tiny and compiled in every build, so a release build never has a missing script;
    /// the console that reads them exists only in the Editor and in development builds.
    /// </summary>
    [CreateAssetMenu(fileName = ResourceName, menuName = "Studio/Debug Console Settings")]
    public sealed class DebugConsoleSettings : ScriptableObject
    {
        /// <summary>Name of the asset inside a <c>Resources</c> folder.</summary>
        public const string ResourceName = "StudioDebugConsole";

        public const int MinLogCapacity = 50;
        public const int MaxLogCapacity = 10000;

        [Tooltip("Turn the console off without removing the module.")]
        [SerializeField]
        private bool _enabled = true;

        [Tooltip("Key that opens and closes the console. The key left of '1' (º on a Spanish keyboard) by default.")]
        [SerializeField]
        private KeyCode _toggleKey = KeyCode.BackQuote;

        [Tooltip("Show a small 'Debug' button in the corner to open the console. Always on for mobile devices, where there is no keyboard.")]
        [SerializeField]
        private bool _showToggleButton;

        [Tooltip("Show FPS and memory in a corner while the console is closed.")]
        [SerializeField]
        private bool _showOverlayWhenClosed;

        [Tooltip("Show FPS, frame time and memory in the console header.")]
        [SerializeField]
        private bool _showStats = true;

        [Tooltip("Show the stack trace of errors under their message.")]
        [SerializeField]
        private bool _showStackTraces;

        [Tooltip("Most recent lines kept in the console.")]
        [SerializeField]
        private int _logCapacity = 1000;

        [Tooltip("Share of the screen height used by the console, from 0.2 to 1.")]
        [SerializeField]
        private float _heightPercent = 0.5f;

        [Tooltip("Size of the console UI. 0 chooses it from the screen DPI.")]
        [SerializeField]
        private float _uiScale;

        public bool Enabled => _enabled;

        public KeyCode ToggleKey => _toggleKey;

        public bool ShowToggleButton => _showToggleButton || Application.isMobilePlatform;

        public bool ShowOverlayWhenClosed => _showOverlayWhenClosed;

        public bool ShowStats => _showStats;

        public bool ShowStackTraces => _showStackTraces;

        public int LogCapacity => Mathf.Clamp(_logCapacity, MinLogCapacity, MaxLogCapacity);

        public float HeightPercent => Mathf.Clamp(_heightPercent, 0.2f, 1f);

        /// <summary>Scale of the IMGUI console. Automatic from the DPI (96 dpi = 1) when the setting is 0.</summary>
        public float EffectiveUiScale
        {
            get
            {
                if (_uiScale > 0f)
                {
                    return Mathf.Clamp(_uiScale, 0.5f, 4f);
                }

                var dpi = Screen.dpi;
                return dpi > 0f ? Mathf.Clamp(dpi / 96f, 1f, 3f) : 1f;
            }
        }
    }
}
