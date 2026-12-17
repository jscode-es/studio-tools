using System;
using UnityEngine;

namespace Studio.Runtime.Dialogue
{
    /// <summary>What dialogues and quests need from an inventory. The Inventory integration provides it when that package is installed.</summary>
    public interface IItemBackend
    {
        /// <summary>How many of the item the player carries.</summary>
        int CountOf(string itemId);

        /// <summary>Adds items and returns how many went in.</summary>
        int Add(string itemId, int count);

        /// <summary>Removes items and returns how many were removed.</summary>
        int Remove(string itemId, int count);
    }

    /// <summary>Turns a translation key into text. The Localization integration provides it when Unity Localization is installed.</summary>
    public interface IDialogueTextResolver
    {
        /// <summary>The text for the key in the table, or <paramref name="fallback"/> when there is none.</summary>
        string Resolve(string table, string key, string fallback);
    }

    /// <summary>
    /// The optional services behind the dialogue system. They are empty until an integration assembly fills them in, so
    /// the core never depends on another module. Everything is reset when entering Play mode, which keeps them correct
    /// when domain reload is turned off.
    /// </summary>
    public static class DialogueServices
    {
        /// <summary>The inventory, or null. Without it item conditions are false and item actions do nothing.</summary>
        public static IItemBackend Items { get; set; }

        /// <summary>The translations, or null. Without it the texts are used as written.</summary>
        public static IDialogueTextResolver Text { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Items = null;
            Text = null;
        }
    }

    /// <summary>Game events raised by dialogues (the Raise Event action) that other systems can listen to.</summary>
    public static class DialogueEvents
    {
        /// <summary>Raised with the name of the event.</summary>
        public static event Action<string> Raised;

        public static void Raise(string eventName)
        {
            if (string.IsNullOrEmpty(eventName))
            {
                return;
            }

            Raised?.Invoke(eventName);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Raised = null;
        }
    }
}
