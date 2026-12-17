using System;
using UnityEngine;

namespace Studio.Editor.Core
{
    /// <summary>Thin logging facade so every Studio message carries the same prefix.</summary>
    public static class StudioLog
    {
        private const string Prefix = "[Studio] ";

        public static void Info(string message) => Debug.Log(Prefix + message);

        public static void Warning(string message) => Debug.LogWarning(Prefix + message);

        public static void Error(string message) => Debug.LogError(Prefix + message);

        public static void Exception(string context, Exception exception)
        {
            Debug.LogError(Prefix + context);
            Debug.LogException(exception);
        }
    }
}
