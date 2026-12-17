#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>
    /// Starts the console with the game and captures logs from the first frame. It only exists in the Editor and in
    /// development builds, because the assembly that contains it is not compiled in release builds.
    /// </summary>
    public static class DebugConsoleHost
    {
        private static DebugConsoleService s_service;
        private static DebugConsoleSettings s_settings;
        private static bool s_subscribed;

        /// <summary>The running service, or null when the console is disabled.</summary>
        public static DebugConsoleService Service => s_service;

        public static DebugConsoleSettings Settings => s_settings;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // Needed when Enter Play Mode runs without a domain reload: statics survive between sessions.
            Stop();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Start()
        {
            Stop();

            var settings = Resources.Load<DebugConsoleSettings>(DebugConsoleSettings.ResourceName);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<DebugConsoleSettings>();
                settings.hideFlags = HideFlags.HideAndDontSave;
            }

            if (!settings.Enabled)
            {
                return;
            }

            s_settings = settings;
            s_service = new DebugConsoleService(new CommandRegistry(), new ConsoleLogBuffer(settings.LogCapacity), () => Time.realtimeSinceStartup);
            DiscoverCommands(s_service);

            Application.logMessageReceivedThreaded += OnLogReceived;
            s_subscribed = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateScreen()
        {
            if (s_service == null || Object.FindFirstObjectByType<DebugConsoleBehaviour>() != null)
            {
                return;
            }

            var host = new GameObject("[Studio Debug Console]");
            Object.DontDestroyOnLoad(host);
            host.AddComponent<DebugConsoleBehaviour>();
        }

        private static void Stop()
        {
            if (s_subscribed)
            {
                Application.logMessageReceivedThreaded -= OnLogReceived;
                s_subscribed = false;
            }

            s_service = null;
            s_settings = null;
        }

        private static void DiscoverCommands(DebugConsoleService service)
        {
            CommandDiscovery.Discover(
                CommandDiscovery.GetGameTypes(),
                service.Registry,
                problem => service.Print(ConsoleLogLevel.Warning, problem));
        }

        private static void OnLogReceived(string message, string stackTrace, LogType type)
        {
            var service = s_service;
            if (service == null)
            {
                return;
            }

            // Realtime clock is not available off the main thread, so the time of a threaded log is the last known one.
            service.Buffer.Add(new ConsoleLogEntry(ConsoleLogEntry.LevelFrom(type), message, stackTrace, s_lastTime));
        }

        private static float s_lastTime;

        internal static void UpdateClock()
        {
            s_lastTime = Time.realtimeSinceStartup;
        }
    }
}
#endif
