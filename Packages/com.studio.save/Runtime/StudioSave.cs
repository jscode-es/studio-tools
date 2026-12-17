using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Studio.Runtime.Save
{
    /// <summary>
    /// The entry point of the Save System for game code: <c>StudioSave.Save("slot1")</c>, <c>StudioSave.Load("slot1")</c>.
    /// It reads the optional <see cref="SaveSettings"/> asset, saves to <c>Application.persistentDataPath</c>, and keeps the
    /// play time and the autosave running while the game plays.
    /// </summary>
    public static class StudioSave
    {
        private static SaveService s_service;
        private static SaveSettings s_settings;
        private static GameObject s_runnerObject;

        /// <summary>The engine behind the facade. Created on first use.</summary>
        public static SaveService Service
        {
            get
            {
                if (s_service == null)
                {
                    Initialise(SaveSettings.Load());
                }

                return s_service;
            }
        }

        public static SaveSettings Settings
        {
            get
            {
                var unused = Service;
                return s_settings;
            }
        }

        /// <summary>Folder where the saves are written.</summary>
        public static string Folder => SaveServiceFactory.FolderFor(Settings);

        /// <summary>Seconds played, saved with each slot and restored by a load. The runner adds to it every frame.</summary>
        public static float PlayTimeSeconds
        {
            get => Service.PlayTimeSeconds;
            set => Service.PlayTimeSeconds = value;
        }

        /// <summary>When false the play time stands still, for example in menus. The default is true.</summary>
        public static bool CountPlayTime { get; set; } = true;

        /// <summary>
        /// Replaces the settings (and so the engine). Call it before registering sections or migrations: they belong to
        /// the engine that was current when they were registered.
        /// </summary>
        public static void Configure(SaveSettings settings)
        {
            Initialise(settings);
        }

        public static event Action<string> Saved;

        public static event Action<string> Loaded;

        public static void RegisterSection(ISaveSection section) => Service.RegisterSection(section);

        public static bool UnregisterSection(ISaveSection section) => Service.UnregisterSection(section);

        public static void RegisterMigration(ISaveMigration migration) => Service.RegisterMigration(migration);

        /// <summary>Registers a migration written as a lambda: from data version <paramref name="fromVersion"/> to the next.</summary>
        public static void RegisterMigration(int fromVersion, Action<SaveFile> migrate)
        {
            Service.RegisterMigration(new DelegateSaveMigration(fromVersion, migrate));
        }

        public static SaveResult Save(string slot, string label = null)
        {
            var result = Service.Save(slot, label, SceneManager.GetActiveScene().name);
            if (!result.Success)
            {
                Debug.LogWarning("[Studio Save] " + result.Message);
            }

            return result;
        }

        public static LoadResult Load(string slot)
        {
            var result = Service.Load(slot);
            if (!result.Success)
            {
                Debug.LogWarning("[Studio Save] " + result.Message);
            }

            foreach (var warning in result.Warnings)
            {
                Debug.LogWarning("[Studio Save] " + warning);
            }

            return result;
        }

        public static bool Exists(string slot) => Service.Exists(slot);

        public static bool Delete(string slot) => Service.Delete(slot);

        /// <summary>Every slot with its summary, newest first. Use it to build a "Load game" menu.</summary>
        public static List<SaveSlotInfo> ListSlots() => Service.ListSlots();

        /// <summary>Saves into the next autosave slot (they rotate, oldest first).</summary>
        public static SaveResult Autosave()
        {
            var count = Settings != null ? Settings.AutosaveSlots : 1;
            var slot = AutosaveRotation.NextSlot(Service.ListSlots(), count);
            return Save(slot, "Autosave");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_service = null;
            s_settings = null;
            s_runnerObject = null;
            CountPlayTime = true;
            Saved = null;
            Loaded = null;
        }

        private static void Initialise(SaveSettings settings)
        {
            s_settings = settings;
            s_service = SaveServiceFactory.Create(settings, new SceneEntityProvider());
            s_service.Saved += slot => Saved?.Invoke(slot);
            s_service.Loaded += slot => Loaded?.Invoke(slot);

            if (Application.isPlaying)
            {
                EnsureRunner();
            }
        }

        private static void EnsureRunner()
        {
            if (s_runnerObject != null)
            {
                return;
            }

            s_runnerObject = new GameObject("Studio Save Runner") { hideFlags = HideFlags.HideAndDontSave };
            s_runnerObject.AddComponent<SaveRunner>();
        }
    }
}
