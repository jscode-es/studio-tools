#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Profiling;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>
    /// The on-screen console. It is drawn with IMGUI on purpose: it needs no UI package, works with any render
    /// pipeline and receives keys through the event system, so it behaves the same with the old and the new Input System.
    /// All logic lives in <see cref="DebugConsoleService"/>; this class only draws and forwards input.
    /// </summary>
    public sealed class DebugConsoleBehaviour : MonoBehaviour
    {
        private const string InputControl = "studio-console-input";
        private const int MaxVisibleLines = 300;
        private const float StatsRefreshSeconds = 0.25f;

        private static readonly Color s_logColor = new Color(0.9f, 0.9f, 0.9f);
        private static readonly Color s_warningColor = new Color(1f, 0.82f, 0.3f);
        private static readonly Color s_errorColor = new Color(1f, 0.45f, 0.4f);
        private static readonly Color s_traceColor = new Color(0.65f, 0.65f, 0.65f);

        private readonly ConsoleFilter _filter = new ConsoleFilter();
        private readonly List<ConsoleLogEntry> _entries = new List<ConsoleLogEntry>();
        private readonly List<string> _lines = new List<string>();
        private readonly FrameStats _frameStats = new FrameStats();

        private DebugConsoleService _service;
        private DebugConsoleSettings _settings;
        private bool _open;
        private bool _autoScroll = true;
        private bool _filterDirty = true;
        private bool _focusRequested;
        private int _builtVersion = -1;
        private int _toggleFrame = -1;
        private string _input = string.Empty;
        private Vector2 _scroll;
        private float _statsTimer;
        private string _statsText = string.Empty;

        private Texture2D _background;
        private GUIStyle _boxStyle;
        private GUIStyle _lineStyle;
        private GUIStyle _traceStyle;
        private GUIStyle _overlayStyle;

        private void Awake()
        {
            _service = DebugConsoleHost.Service;
            _settings = DebugConsoleHost.Settings;
            if (_service == null || _settings == null)
            {
                enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (_background != null)
            {
                Destroy(_background);
            }
        }

        private void Update()
        {
            DebugConsoleHost.UpdateClock();
            _frameStats.Add(Time.unscaledDeltaTime);

            _statsTimer += Time.unscaledDeltaTime;
            if (_statsTimer >= StatsRefreshSeconds)
            {
                _statsTimer = 0f;
                _statsText = BuildStatsText();
            }

            if (_open)
            {
                RefreshVisible();
            }
        }

        private void OnGUI()
        {
            if (_service == null)
            {
                return;
            }

            var current = Event.current;
            if (current.type == EventType.KeyDown)
            {
                if (_settings.ToggleKey != KeyCode.None && current.keyCode == _settings.ToggleKey)
                {
                    Toggle();
                    current.Use();
                    return;
                }

                // Some platforms send the typed character as a second event right after the key; do not type the toggle key.
                if (current.keyCode == KeyCode.None && Time.frameCount == _toggleFrame)
                {
                    current.Use();
                    return;
                }
            }

            EnsureStyles();

            var scale = _settings.EffectiveUiScale;
            var previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var width = Screen.width / scale;
            var height = Screen.height / scale;

            if (_open)
            {
                DrawConsole(width, height);
            }
            else
            {
                DrawClosed(width);
            }

            GUI.matrix = previousMatrix;
        }

        // ---- Drawing ----

        private void DrawClosed(float width)
        {
            if (_settings.ShowOverlayWhenClosed)
            {
                GUI.Label(new Rect(8f, 4f, 420f, 24f), _statsText, _overlayStyle);
            }

            if (_settings.ShowToggleButton && GUI.Button(new Rect(width - 84f, 8f, 76f, 30f), "Debug"))
            {
                Toggle();
            }
        }

        private void DrawConsole(float width, float height)
        {
            var area = new Rect(0f, 0f, width, height * _settings.HeightPercent);
            GUI.Box(area, GUIContent.none, _boxStyle);

            GUILayout.BeginArea(new Rect(area.x + 6f, area.y + 4f, area.width - 12f, area.height - 8f));
            DrawToolbar();

            if (_settings.ShowStats)
            {
                GUILayout.Label(_statsText, _overlayStyle);
            }

            DrawLines();
            DrawInput();
            GUILayout.EndArea();
        }

        private void DrawToolbar()
        {
            GUILayout.BeginHorizontal();

            var buffer = _service.Buffer;
            var showLogs = GUILayout.Toggle(_filter.ShowLogs, "Logs " + buffer.CountOf(ConsoleLogLevel.Log), GUILayout.Width(86f));
            var showWarnings = GUILayout.Toggle(_filter.ShowWarnings, "Warnings " + buffer.CountOf(ConsoleLogLevel.Warning), GUILayout.Width(110f));
            var showErrors = GUILayout.Toggle(_filter.ShowErrors, "Errors " + buffer.CountOf(ConsoleLogLevel.Error), GUILayout.Width(90f));

            GUILayout.Space(8f);
            GUILayout.Label("Filter", GUILayout.Width(36f));
            var text = GUILayout.TextField(_filter.Text, GUILayout.MinWidth(80f), GUILayout.ExpandWidth(true));

            _autoScroll = GUILayout.Toggle(_autoScroll, "Auto-scroll", GUILayout.Width(96f));

            if (GUILayout.Button("Clear", GUILayout.Width(60f)))
            {
                buffer.Clear();
            }

            if (GUILayout.Button("Close", GUILayout.Width(60f)))
            {
                Toggle();
            }

            GUILayout.EndHorizontal();

            if (showLogs != _filter.ShowLogs || showWarnings != _filter.ShowWarnings
                || showErrors != _filter.ShowErrors || text != _filter.Text)
            {
                _filter.ShowLogs = showLogs;
                _filter.ShowWarnings = showWarnings;
                _filter.ShowErrors = showErrors;
                _filter.Text = text;
                _filterDirty = true;
            }
        }

        private void DrawLines()
        {
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));

            for (var i = 0; i < _entries.Count && i < _lines.Count; i++)
            {
                var entry = _entries[i];
                GUI.contentColor = ColorFor(entry.Level);
                GUILayout.Label(_lines[i], _lineStyle);

                if (_settings.ShowStackTraces && entry.Level == ConsoleLogLevel.Error && entry.StackTrace.Length > 0)
                {
                    GUI.contentColor = s_traceColor;
                    GUILayout.Label(entry.StackTrace.TrimEnd(), _traceStyle);
                }
            }

            GUI.contentColor = Color.white;
            GUILayout.EndScrollView();
        }

        private void DrawInput()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(">", GUILayout.Width(14f));

            HandleInputKeys();
            GUI.SetNextControlName(InputControl);
            _input = GUILayout.TextField(_input, GUILayout.ExpandWidth(true));

            if (GUILayout.Button("Run", GUILayout.Width(60f)))
            {
                Submit();
            }

            GUILayout.EndHorizontal();

            if (_focusRequested && Event.current.type == EventType.Repaint)
            {
                GUI.FocusControl(InputControl);
                _focusRequested = false;
            }
        }

        // ---- Input ----

        private void HandleInputKeys()
        {
            var current = Event.current;
            if (current.type != EventType.KeyDown || GUI.GetNameOfFocusedControl() != InputControl)
            {
                return;
            }

            switch (current.keyCode)
            {
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    Submit();
                    current.Use();
                    break;
                case KeyCode.UpArrow:
                    ReplaceInput(_service.History.Previous());
                    current.Use();
                    break;
                case KeyCode.DownArrow:
                    ReplaceInput(_service.History.Next());
                    current.Use();
                    break;
                case KeyCode.Tab:
                    ReplaceInput(_service.Complete(_input));
                    current.Use();
                    break;
            }
        }

        private void ReplaceInput(string text)
        {
            if (text == null)
            {
                return;
            }

            _input = text;

            var editor = (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl);
            if (editor != null)
            {
                editor.text = text;
                editor.MoveTextEnd();
            }
        }

        private void Submit()
        {
            _service.Execute(_input);
            _input = string.Empty;
            _focusRequested = true;
            _filterDirty = true;
        }

        private void Toggle()
        {
            _open = !_open;
            _toggleFrame = Time.frameCount;
            if (_open)
            {
                _focusRequested = true;
                _filterDirty = true;
            }
        }

        // ---- Data ----

        private void RefreshVisible()
        {
            var version = _service.Buffer.Version;
            if (!_filterDirty && version == _builtVersion)
            {
                return;
            }

            _builtVersion = version;
            _filterDirty = false;
            _service.Buffer.Query(_filter, MaxVisibleLines, _entries);

            _lines.Clear();
            foreach (var entry in _entries)
            {
                _lines.Add("[" + entry.Time.ToString("0.0", CultureInfo.InvariantCulture) + "] " + entry.Message);
            }

            if (_autoScroll)
            {
                _scroll.y = float.MaxValue;
            }
        }

        private string BuildStatsText()
        {
            var managed = System.GC.GetTotalMemory(false) / 1048576f;
            var allocated = Profiler.GetTotalAllocatedMemoryLong() / 1048576f;
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0:0} FPS    {1:0.0} ms (worst {2:0.0})    Managed {3:0.0} MB    Unity {4:0.0} MB",
                _frameStats.AverageFps,
                _frameStats.AverageFrameMilliseconds,
                _frameStats.WorstFrameMilliseconds,
                managed,
                allocated);
        }

        private static Color ColorFor(ConsoleLogLevel level)
        {
            switch (level)
            {
                case ConsoleLogLevel.Warning: return s_warningColor;
                case ConsoleLogLevel.Error: return s_errorColor;
                default: return s_logColor;
            }
        }

        private void EnsureStyles()
        {
            if (_boxStyle != null)
            {
                return;
            }

            _background = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            _background.SetPixel(0, 0, new Color(0.07f, 0.08f, 0.1f, 0.93f));
            _background.Apply();

            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = _background;

            _lineStyle = new GUIStyle(GUI.skin.label)
            {
                wordWrap = true,
                fontSize = 13,
                margin = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(2, 2, 1, 1),
            };

            _traceStyle = new GUIStyle(_lineStyle)
            {
                fontSize = 11,
                padding = new RectOffset(16, 2, 0, 2),
            };

            _overlayStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.75f, 0.9f, 1f) },
            };
        }
    }
}
#endif
