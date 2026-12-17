#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using UnityEngine;

namespace Studio.Runtime.Diagnostics
{
    public enum ConsoleLogLevel
    {
        Log,
        Warning,
        Error
    }

    /// <summary>One line of the console: a captured Unity log or the output of a command.</summary>
    public readonly struct ConsoleLogEntry
    {
        public ConsoleLogEntry(ConsoleLogLevel level, string message, string stackTrace, float time)
        {
            Level = level;
            Message = message ?? string.Empty;
            StackTrace = stackTrace ?? string.Empty;
            Time = time;
        }

        public ConsoleLogLevel Level { get; }

        public string Message { get; }

        public string StackTrace { get; }

        /// <summary>Seconds since the game started (<c>Time.realtimeSinceStartup</c>).</summary>
        public float Time { get; }

        /// <summary>Maps Unity's log types to the three levels the console shows. Asserts and exceptions are errors.</summary>
        public static ConsoleLogLevel LevelFrom(LogType type)
        {
            switch (type)
            {
                case LogType.Warning: return ConsoleLogLevel.Warning;
                case LogType.Log: return ConsoleLogLevel.Log;
                default: return ConsoleLogLevel.Error;
            }
        }
    }

    /// <summary>What the console currently shows: which levels and which text.</summary>
    public sealed class ConsoleFilter
    {
        public bool ShowLogs { get; set; } = true;

        public bool ShowWarnings { get; set; } = true;

        public bool ShowErrors { get; set; } = true;

        /// <summary>Case-insensitive text that must appear in the message. Empty shows everything.</summary>
        public string Text { get; set; } = string.Empty;

        public bool Matches(in ConsoleLogEntry entry)
        {
            switch (entry.Level)
            {
                case ConsoleLogLevel.Log when !ShowLogs:
                case ConsoleLogLevel.Warning when !ShowWarnings:
                case ConsoleLogLevel.Error when !ShowErrors:
                    return false;
            }

            return string.IsNullOrEmpty(Text)
                   || entry.Message.IndexOf(Text, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
#endif
