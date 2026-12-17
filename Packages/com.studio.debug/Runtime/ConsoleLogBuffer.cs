#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>
    /// Fixed-capacity store of console lines. Thread-safe: Unity can log from other threads, and the console
    /// receives those logs through <c>Application.logMessageReceivedThreaded</c>.
    /// </summary>
    public sealed class ConsoleLogBuffer
    {
        public const int MinCapacity = DebugConsoleSettings.MinLogCapacity;
        public const int MaxCapacity = DebugConsoleSettings.MaxLogCapacity;

        private readonly object _lock = new object();
        private readonly Queue<ConsoleLogEntry> _entries = new Queue<ConsoleLogEntry>();
        private readonly int[] _counts = new int[3];
        private int _capacity;
        private int _version;

        public ConsoleLogBuffer(int capacity)
        {
            _capacity = Clamp(capacity);
        }

        public int Capacity
        {
            get
            {
                lock (_lock)
                {
                    return _capacity;
                }
            }
        }

        public int Count
        {
            get
            {
                lock (_lock)
                {
                    return _entries.Count;
                }
            }
        }

        /// <summary>Changes on every add or clear, so the UI knows when to rebuild its list.</summary>
        public int Version
        {
            get
            {
                lock (_lock)
                {
                    return _version;
                }
            }
        }

        public int CountOf(ConsoleLogLevel level)
        {
            lock (_lock)
            {
                return _counts[(int)level];
            }
        }

        public void Add(ConsoleLogEntry entry)
        {
            lock (_lock)
            {
                _entries.Enqueue(entry);
                _counts[(int)entry.Level]++;
                while (_entries.Count > _capacity)
                {
                    var removed = _entries.Dequeue();
                    _counts[(int)removed.Level]--;
                }

                _version++;
            }
        }

        public void Clear()
        {
            lock (_lock)
            {
                _entries.Clear();
                Array.Clear(_counts, 0, _counts.Length);
                _version++;
            }
        }

        /// <summary>
        /// Fills <paramref name="result"/> with the newest entries that pass the filter, oldest first.
        /// At most <paramref name="maxEntries"/> are returned.
        /// </summary>
        public void Query(ConsoleFilter filter, int maxEntries, List<ConsoleLogEntry> result)
        {
            if (filter == null)
            {
                throw new ArgumentNullException(nameof(filter));
            }

            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            result.Clear();
            if (maxEntries <= 0)
            {
                return;
            }

            lock (_lock)
            {
                foreach (var entry in _entries)
                {
                    if (filter.Matches(entry))
                    {
                        result.Add(entry);
                    }
                }
            }

            if (result.Count > maxEntries)
            {
                result.RemoveRange(0, result.Count - maxEntries);
            }
        }

        private static int Clamp(int capacity)
        {
            return capacity < MinCapacity ? MinCapacity : (capacity > MaxCapacity ? MaxCapacity : capacity);
        }
    }
}
#endif
