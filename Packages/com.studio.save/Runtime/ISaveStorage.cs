using System.Collections.Generic;
using System.IO;

namespace Studio.Runtime.Save
{
    /// <summary>Where the save files live. The game uses the disk; tests use memory.</summary>
    public interface ISaveStorage
    {
        bool Exists(string slot);

        /// <summary>The bytes of the slot, or null when it does not exist.</summary>
        byte[] Read(string slot);

        /// <summary>The bytes of the copy kept before the last write, or null when there is none.</summary>
        byte[] ReadBackup(string slot);

        /// <summary>Stores the bytes and keeps the previous version of the slot as its backup.</summary>
        void Write(string slot, byte[] data);

        /// <summary>Deletes the slot and its backup. Returns false when there was nothing to delete.</summary>
        bool Delete(string slot);

        IReadOnlyList<string> ListSlots();

        long SizeOf(string slot);
    }

    /// <summary>
    /// Saves as files in a folder: <c>slot.sav</c>, plus <c>slot.bak</c> with the previous version. A write goes to a
    /// temporary file first, so a crash in the middle never leaves a half-written save as the only copy.
    /// </summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        private const string Extension = ".sav";
        private const string BackupExtension = ".bak";
        private const string TemporaryExtension = ".tmp";

        private readonly string _folder;

        public FileSaveStorage(string folder)
        {
            _folder = folder;
        }

        public string Folder => _folder;

        public string PathOf(string slot) => Path.Combine(_folder, slot + Extension);

        public bool Exists(string slot) => File.Exists(PathOf(slot));

        public byte[] Read(string slot)
        {
            var path = PathOf(slot);
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        }

        public byte[] ReadBackup(string slot)
        {
            var path = Path.Combine(_folder, slot + BackupExtension);
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        }

        public void Write(string slot, byte[] data)
        {
            Directory.CreateDirectory(_folder);
            var path = PathOf(slot);
            var temporary = Path.Combine(_folder, slot + TemporaryExtension);
            File.WriteAllBytes(temporary, data);

            if (File.Exists(path))
            {
                File.Copy(path, Path.Combine(_folder, slot + BackupExtension), true);
                File.Delete(path);
            }

            File.Move(temporary, path);
        }

        public bool Delete(string slot)
        {
            var deleted = false;
            foreach (var path in new[] { PathOf(slot), Path.Combine(_folder, slot + BackupExtension), Path.Combine(_folder, slot + TemporaryExtension) })
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                    deleted = true;
                }
            }

            return deleted;
        }

        public IReadOnlyList<string> ListSlots()
        {
            var slots = new List<string>();
            if (!Directory.Exists(_folder))
            {
                return slots;
            }

            foreach (var path in Directory.GetFiles(_folder, "*" + Extension))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                if (SaveSlotId.IsValid(name))
                {
                    slots.Add(name);
                }
            }

            slots.Sort(System.StringComparer.Ordinal);
            return slots;
        }

        public long SizeOf(string slot)
        {
            var path = PathOf(slot);
            return File.Exists(path) ? new FileInfo(path).Length : 0L;
        }
    }

    /// <summary>Saves kept in memory. For tests, and for platforms without a writable folder.</summary>
    public sealed class MemorySaveStorage : ISaveStorage
    {
        private readonly Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>();
        private readonly Dictionary<string, byte[]> _backups = new Dictionary<string, byte[]>();

        public bool Exists(string slot) => _files.ContainsKey(slot);

        public byte[] Read(string slot) => _files.TryGetValue(slot, out var data) ? (byte[])data.Clone() : null;

        public byte[] ReadBackup(string slot) => _backups.TryGetValue(slot, out var data) ? (byte[])data.Clone() : null;

        public void Write(string slot, byte[] data)
        {
            if (_files.TryGetValue(slot, out var previous))
            {
                _backups[slot] = previous;
            }

            _files[slot] = (byte[])data.Clone();
        }

        public bool Delete(string slot)
        {
            var deleted = _files.Remove(slot);
            deleted |= _backups.Remove(slot);
            return deleted;
        }

        public IReadOnlyList<string> ListSlots()
        {
            var slots = new List<string>(_files.Keys);
            slots.Sort(System.StringComparer.Ordinal);
            return slots;
        }

        public long SizeOf(string slot) => _files.TryGetValue(slot, out var data) ? data.Length : 0L;
    }
}
