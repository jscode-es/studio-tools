using System;
using System.Collections.Generic;

namespace Studio.Runtime.Save
{
    public sealed class SaveOptions
    {
        /// <summary>The version of the game's data. New saves get it; older saves are migrated up to it.</summary>
        public int DataVersion { get; set; } = 1;

        /// <summary>Encrypts the files when not empty.</summary>
        public string Passphrase { get; set; }

        /// <summary>Indents the JSON so it is readable. Ignored when encrypting.</summary>
        public bool PrettyPrint { get; set; } = true;
    }

    public sealed class SaveResult
    {
        public SaveResult(bool success, string slot, string message, long bytes = 0)
        {
            Success = success;
            Slot = slot;
            Message = message;
            Bytes = bytes;
        }

        public bool Success { get; }

        public string Slot { get; }

        public string Message { get; }

        public long Bytes { get; }
    }

    public sealed class LoadResult
    {
        public LoadResult(bool success, string slot, string message)
        {
            Success = success;
            Slot = slot;
            Message = message;
        }

        public bool Success { get; }

        public string Slot { get; }

        public string Message { get; }

        /// <summary>The main file was damaged and the previous version of the slot was loaded instead.</summary>
        public bool UsedBackup { get; set; }

        /// <summary>The data version of the file before migrating, or -1 when it needed no migration.</summary>
        public int MigratedFrom { get; set; } = -1;

        /// <summary>Things that did not match but did not stop the load (objects or sections missing).</summary>
        public List<string> Warnings { get; } = new List<string>();

        /// <summary>States that failed to restore. The load stops being reliable when there are any.</summary>
        public List<string> Errors { get; } = new List<string>();
    }

    public enum SaveSlotStatus
    {
        Ok,
        Corrupt,
        Encrypted,
        NewerVersion,
    }

    /// <summary>What the slot list shows about a save, read without applying it.</summary>
    public sealed class SaveSlotInfo
    {
        public string Id { get; set; }

        public SaveSlotStatus Status { get; set; }

        public string Error { get; set; }

        public string Label { get; set; }

        public string Scene { get; set; }

        public DateTime? SavedAtUtc { get; set; }

        public float PlayTimeSeconds { get; set; }

        public int DataVersion { get; set; }

        public long SizeBytes { get; set; }

        public bool HasBackup { get; set; }
    }

    /// <summary>
    /// The save engine: captures the game into a file, reads it back through migrations and applies it. It knows
    /// nothing about the scene or the disk (those come in as <see cref="ISaveEntityProvider"/> and
    /// <see cref="ISaveStorage"/>), which is what makes it testable. Games use it through <see cref="StudioSave"/>.
    /// </summary>
    public sealed class SaveService
    {
        private readonly ISaveStorage _storage;
        private readonly SaveOptions _options;
        private readonly ISaveEntityProvider _entities;
        private readonly List<ISaveSection> _sections = new List<ISaveSection>();
        private readonly List<ISaveMigration> _migrations = new List<ISaveMigration>();

        public SaveService(ISaveStorage storage, SaveOptions options, ISaveEntityProvider entities = null)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _options = options ?? new SaveOptions();
            _entities = entities;
        }

        /// <summary>The clock, replaceable in tests.</summary>
        public Func<DateTime> UtcNow { get; set; } = () => DateTime.UtcNow;

        /// <summary>Seconds played. Saved with the file and restored by a load.</summary>
        public float PlayTimeSeconds { get; set; }

        public int DataVersion => _options.DataVersion;

        public ISaveStorage Storage => _storage;

        /// <summary>Raised just before the game is captured, so it can write pending data into its sections.</summary>
        public event Action BeforeSave;

        public event Action<string> Saved;

        public event Action<string> Loaded;

        public void RegisterSection(ISaveSection section)
        {
            if (section == null)
            {
                throw new ArgumentNullException(nameof(section));
            }

            if (string.IsNullOrEmpty(section.SectionKey))
            {
                throw new ArgumentException("A save section needs a key.", nameof(section));
            }

            foreach (var existing in _sections)
            {
                if (existing.SectionKey == section.SectionKey)
                {
                    throw new ArgumentException($"There is already a save section with the key '{section.SectionKey}'.", nameof(section));
                }
            }

            _sections.Add(section);
        }

        public bool UnregisterSection(ISaveSection section) => _sections.Remove(section);

        public void RegisterMigration(ISaveMigration migration)
        {
            if (migration == null)
            {
                throw new ArgumentNullException(nameof(migration));
            }

            foreach (var existing in _migrations)
            {
                if (existing.FromVersion == migration.FromVersion)
                {
                    throw new ArgumentException($"There is already a migration from data version {migration.FromVersion}.", nameof(migration));
                }
            }

            _migrations.Add(migration);
        }

        // ------------------------------------------------------------------ Save

        public SaveResult Save(string slot, string label = null, string sceneName = null)
        {
            if (!SaveSlotId.IsValid(slot, out var slotError))
            {
                return new SaveResult(false, slot, slotError);
            }

            try
            {
                BeforeSave?.Invoke();

                var file = new SaveFile
                {
                    DataVersion = _options.DataVersion,
                    PlayTimeSeconds = PlayTimeSeconds,
                    Label = label,
                    Scene = sceneName,
                };
                file.SetSavedAt(UtcNow());

                foreach (var section in _sections)
                {
                    var json = section.Capture();
                    if (json != null)
                    {
                        file.Sections.Add(new SaveBlock { Key = section.SectionKey, Json = json });
                    }
                }

                var problems = new List<string>();
                if (_entities != null)
                {
                    file.Entities = _entities.Capture(problems) ?? new List<SaveEntity>();
                }

                var bytes = SaveSerializer.Serialize(file, _options.PrettyPrint, _options.Passphrase);

                // Read it back before touching the slot: a save that cannot be loaded is worse than no save.
                var check = SaveSerializer.Deserialize(bytes, _options.Passphrase);
                if (!check.Ok)
                {
                    return new SaveResult(false, slot, "The save could not be read back, so it was not written: " + check.Error);
                }

                _storage.Write(slot, bytes);
                Saved?.Invoke(slot);

                var message = problems.Count == 0 ? $"Saved '{slot}'." : $"Saved '{slot}' with {problems.Count} warning(s): {string.Join(" ", problems)}";
                return new SaveResult(true, slot, message, bytes.Length);
            }
            catch (Exception exception)
            {
                return new SaveResult(false, slot, "The save failed: " + exception.Message);
            }
        }

        // ------------------------------------------------------------------ Load

        public LoadResult Load(string slot)
        {
            if (!SaveSlotId.IsValid(slot, out var slotError))
            {
                return new LoadResult(false, slot, slotError);
            }

            if (!TryReadFile(slot, out var file, out var usedBackup, out var readError))
            {
                return new LoadResult(false, slot, readError);
            }

            var migratedFrom = file.DataVersion;
            if (!SaveMigrator.TryMigrate(file, _options.DataVersion, _migrations, out var migrationError))
            {
                return new LoadResult(false, slot, migrationError);
            }

            var result = new LoadResult(true, slot, $"Loaded '{slot}'.")
            {
                UsedBackup = usedBackup,
                MigratedFrom = migratedFrom != file.DataVersion ? migratedFrom : -1,
            };

            try
            {
                Apply(file, result);
            }
            catch (Exception exception)
            {
                result.Errors.Add("Applying the save failed: " + exception.Message);
            }

            PlayTimeSeconds = file.PlayTimeSeconds;
            var success = result.Errors.Count == 0;
            var message = success ? $"Loaded '{slot}'." : $"Loaded '{slot}' with {result.Errors.Count} error(s): {string.Join(" ", result.Errors)}";
            if (usedBackup)
            {
                message += " The main file was damaged, so the previous version was used.";
            }

            var final = new LoadResult(success, slot, message)
            {
                UsedBackup = result.UsedBackup,
                MigratedFrom = result.MigratedFrom,
            };
            final.Warnings.AddRange(result.Warnings);
            final.Errors.AddRange(result.Errors);

            Loaded?.Invoke(slot);
            return final;
        }

        private void Apply(SaveFile file, LoadResult result)
        {
            var known = new HashSet<string>();
            foreach (var section in _sections)
            {
                known.Add(section.SectionKey);
                var block = file.FindSection(section.SectionKey);
                if (block == null)
                {
                    result.Warnings.Add($"The save has no data for '{section.SectionKey}'.");
                    continue;
                }

                try
                {
                    section.Restore(block.Json);
                }
                catch (Exception exception)
                {
                    result.Errors.Add($"Section '{section.SectionKey}': {exception.Message}");
                }
            }

            foreach (var block in file.Sections)
            {
                if (block != null && !known.Contains(block.Key))
                {
                    result.Warnings.Add($"The save has data for '{block.Key}', which the game does not use.");
                }
            }

            if (_entities == null)
            {
                return;
            }

            var report = _entities.Restore(file.Entities);
            foreach (var id in report.MissingIds)
            {
                result.Warnings.Add($"The object '{id}' is not in the scene.");
            }

            result.Errors.AddRange(report.Problems);
        }

        // ------------------------------------------------------------------ Files

        /// <summary>
        /// Reads and decodes a slot without applying it. If the main file is damaged, tries the backup.
        /// </summary>
        public bool TryReadFile(string slot, out SaveFile file, out bool usedBackup, out string error)
        {
            file = null;
            usedBackup = false;

            byte[] bytes;
            try
            {
                bytes = _storage.Read(slot);
            }
            catch (Exception exception)
            {
                error = "The save could not be read: " + exception.Message;
                return false;
            }

            if (bytes == null)
            {
                error = $"There is no save in slot '{slot}'.";
                return false;
            }

            var read = SaveSerializer.Deserialize(bytes, _options.Passphrase);
            if (read.Ok)
            {
                file = read.File;
                error = null;
                return true;
            }

            // A wrong passphrase or a newer file is not damage: the backup would not help.
            var backupBytes = IsDamage(read.Error) ? SafeReadBackup(slot) : null;
            if (backupBytes != null)
            {
                var backup = SaveSerializer.Deserialize(backupBytes, _options.Passphrase);
                if (backup.Ok)
                {
                    file = backup.File;
                    usedBackup = true;
                    error = null;
                    return true;
                }
            }

            error = read.Error;
            return false;
        }

        /// <summary>Writes an already built file into a slot (used by the editor to edit and duplicate saves).</summary>
        public SaveResult WriteFile(string slot, SaveFile file)
        {
            if (!SaveSlotId.IsValid(slot, out var slotError))
            {
                return new SaveResult(false, slot, slotError);
            }

            try
            {
                var bytes = SaveSerializer.Serialize(file, _options.PrettyPrint, _options.Passphrase);
                var check = SaveSerializer.Deserialize(bytes, _options.Passphrase);
                if (!check.Ok)
                {
                    return new SaveResult(false, slot, "The file could not be read back, so it was not written: " + check.Error);
                }

                _storage.Write(slot, bytes);
                return new SaveResult(true, slot, $"Wrote '{slot}'.", bytes.Length);
            }
            catch (Exception exception)
            {
                return new SaveResult(false, slot, "The write failed: " + exception.Message);
            }
        }

        public SaveResult Duplicate(string fromSlot, string toSlot)
        {
            if (!TryReadFile(fromSlot, out var file, out _, out var error))
            {
                return new SaveResult(false, toSlot, error);
            }

            return WriteFile(toSlot, file);
        }

        public bool Exists(string slot) => SaveSlotId.IsValid(slot) && _storage.Exists(slot);

        public bool Delete(string slot)
        {
            if (!SaveSlotId.IsValid(slot))
            {
                return false;
            }

            try
            {
                return _storage.Delete(slot);
            }
            catch (Exception)
            {
                return false;
            }
        }

        // ------------------------------------------------------------------ Listing

        public SaveSlotInfo Inspect(string slot)
        {
            var info = new SaveSlotInfo { Id = slot };
            byte[] bytes;
            try
            {
                bytes = _storage.Read(slot);
                info.HasBackup = _storage.ReadBackup(slot) != null;
                info.SizeBytes = _storage.SizeOf(slot);
            }
            catch (Exception exception)
            {
                info.Status = SaveSlotStatus.Corrupt;
                info.Error = exception.Message;
                return info;
            }

            var read = SaveSerializer.Deserialize(bytes, _options.Passphrase);
            if (!read.Ok)
            {
                info.Error = read.Error;
                info.Status = read.WasEncrypted && string.IsNullOrEmpty(_options.Passphrase)
                    ? SaveSlotStatus.Encrypted
                    : read.Error.Contains("newer version") ? SaveSlotStatus.NewerVersion : SaveSlotStatus.Corrupt;
                return info;
            }

            var file = read.File;
            info.Label = file.Label;
            info.Scene = file.Scene;
            info.PlayTimeSeconds = file.PlayTimeSeconds;
            info.DataVersion = file.DataVersion;
            info.Status = file.DataVersion > _options.DataVersion ? SaveSlotStatus.NewerVersion : SaveSlotStatus.Ok;
            if (info.Status == SaveSlotStatus.NewerVersion)
            {
                info.Error = "Made by a newer version of the game.";
            }

            if (file.TryGetSavedAt(out var savedAt))
            {
                info.SavedAtUtc = savedAt;
            }

            return info;
        }

        /// <summary>Every slot with its summary, newest first. Slots whose date cannot be read go last.</summary>
        public List<SaveSlotInfo> ListSlots()
        {
            var list = new List<SaveSlotInfo>();
            IReadOnlyList<string> slots;
            try
            {
                slots = _storage.ListSlots();
            }
            catch (Exception)
            {
                return list;
            }

            foreach (var slot in slots)
            {
                list.Add(Inspect(slot));
            }

            list.Sort((a, b) =>
            {
                if (a.SavedAtUtc.HasValue && b.SavedAtUtc.HasValue)
                {
                    return b.SavedAtUtc.Value.CompareTo(a.SavedAtUtc.Value);
                }

                if (a.SavedAtUtc.HasValue != b.SavedAtUtc.HasValue)
                {
                    return a.SavedAtUtc.HasValue ? -1 : 1;
                }

                return string.CompareOrdinal(a.Id, b.Id);
            });
            return list;
        }

        private byte[] SafeReadBackup(string slot)
        {
            try
            {
                return _storage.ReadBackup(slot);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool IsDamage(string error)
        {
            return error != null
                   && !error.Contains("passphrase")
                   && !error.Contains("newer version");
        }
    }
}
