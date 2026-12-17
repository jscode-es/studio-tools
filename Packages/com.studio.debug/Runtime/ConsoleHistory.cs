#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>Commands typed before, navigated with the Up and Down keys like a shell.</summary>
    public sealed class ConsoleHistory
    {
        private readonly List<string> _lines = new List<string>();
        private readonly int _capacity;
        private int _cursor;

        public ConsoleHistory(int capacity = 100)
        {
            _capacity = capacity < 1 ? 1 : capacity;
            _cursor = 0;
        }

        public int Count => _lines.Count;

        /// <summary>Adds a command. Empty lines and a repeat of the last command are ignored. Resets navigation.</summary>
        public void Add(string line)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                var trimmed = line.Trim();
                if (_lines.Count == 0 || _lines[_lines.Count - 1] != trimmed)
                {
                    _lines.Add(trimmed);
                    if (_lines.Count > _capacity)
                    {
                        _lines.RemoveAt(0);
                    }
                }
            }

            _cursor = _lines.Count;
        }

        /// <summary>Moves to the previous (older) command. Returns null when there is no history.</summary>
        public string Previous()
        {
            if (_lines.Count == 0)
            {
                return null;
            }

            if (_cursor > 0)
            {
                _cursor--;
            }

            return _lines[_cursor];
        }

        /// <summary>Moves to the next (newer) command. Past the newest one it returns an empty line.</summary>
        public string Next()
        {
            if (_lines.Count == 0)
            {
                return null;
            }

            if (_cursor < _lines.Count)
            {
                _cursor++;
            }

            return _cursor >= _lines.Count ? string.Empty : _lines[_cursor];
        }
    }
}
#endif
