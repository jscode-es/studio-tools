using System;
using System.Collections.Generic;
using System.Globalization;

namespace Studio.Runtime.Save
{
    /// <summary>A named piece of saved data: its key and the JSON of the data.</summary>
    [Serializable]
    public sealed class SaveBlock
    {
        public string Key;
        public string Json;
    }

    /// <summary>The saved state of one <see cref="Saveable"/> object in the scene.</summary>
    [Serializable]
    public sealed class SaveEntity
    {
        public string Id;

        /// <summary>Whether the object was active when it was saved.</summary>
        public bool Active = true;

        /// <summary>One block per state component on the object.</summary>
        public List<SaveBlock> States = new List<SaveBlock>();
    }

    /// <summary>
    /// Everything in a save file: a header the slot list can show, game-wide sections and the state of the scene
    /// objects. Stored as JSON; <see cref="DataVersion"/> is the version of the game's own data, used for migrations.
    /// </summary>
    [Serializable]
    public sealed class SaveFile
    {
        /// <summary>The layout of the file itself. 0 until it is written, so an empty JSON is not mistaken for a save.</summary>
        public const int CurrentFormat = 1;

        public int Format;

        /// <summary>The version of the game's data. Raise it when the saved data changes shape, and add a migration.</summary>
        public int DataVersion = 1;

        public string SavedAtUtc;
        public float PlayTimeSeconds;
        public string Label;

        /// <summary>The active scene when the save was made, for the slot list.</summary>
        public string Scene;

        public List<SaveBlock> Sections = new List<SaveBlock>();
        public List<SaveEntity> Entities = new List<SaveEntity>();

        public SaveBlock FindSection(string key)
        {
            if (Sections == null)
            {
                return null;
            }

            for (var i = 0; i < Sections.Count; i++)
            {
                if (Sections[i] != null && Sections[i].Key == key)
                {
                    return Sections[i];
                }
            }

            return null;
        }

        /// <summary>Adds the section, or replaces its JSON when it exists. Handy inside migrations.</summary>
        public void SetSection(string key, string json)
        {
            if (Sections == null)
            {
                Sections = new List<SaveBlock>();
            }

            var existing = FindSection(key);
            if (existing != null)
            {
                existing.Json = json;
            }
            else
            {
                Sections.Add(new SaveBlock { Key = key, Json = json });
            }
        }

        public bool RemoveSection(string key)
        {
            var existing = FindSection(key);
            return existing != null && Sections.Remove(existing);
        }

        public void SetSavedAt(DateTime utc)
        {
            SavedAtUtc = utc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
        }

        public bool TryGetSavedAt(out DateTime utc)
        {
            return DateTime.TryParse(SavedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out utc);
        }

        /// <summary>Replaces lists that came back null from the JSON.</summary>
        public void Normalize()
        {
            if (Sections == null)
            {
                Sections = new List<SaveBlock>();
            }

            if (Entities == null)
            {
                Entities = new List<SaveEntity>();
            }

            foreach (var entity in Entities)
            {
                if (entity != null && entity.States == null)
                {
                    entity.States = new List<SaveBlock>();
                }
            }
        }
    }
}
