using System;
using System.IO;
using UnityEngine;

namespace Studio.Editor.Core
{
    /// <summary>
    /// Keeps <see cref="StudioToolState"/> on disk, in the project's <c>UserSettings</c> folder. That folder is the user's
    /// own and is not committed, so recents, favourites and saved presets are personal and never end up in the team's
    /// repository. A file that cannot be read is moved aside, never silently overwritten.
    /// </summary>
    public sealed class StudioToolStateStore
    {
        public const string FileName = "StudioToolState.json";

        private static StudioToolStateStore s_default;

        private readonly string _path;
        private StudioToolStateFile _file;

        public StudioToolStateStore(string path)
        {
            _path = path ?? throw new ArgumentNullException(nameof(path));
        }

        /// <summary>The store of the open project.</summary>
        public static StudioToolStateStore Default => s_default ?? (s_default = new StudioToolStateStore(DefaultPath));

        public static string DefaultPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "UserSettings", FileName));

        public string FilePath => _path;

        /// <summary>The state of a tool. It is the live object: change it and call <see cref="Save"/>.</summary>
        public StudioToolState For(string toolId)
        {
            return Data().Get(toolId);
        }

        /// <summary>Writes everything to disk. Returns false (and logs) when it cannot.</summary>
        public bool Save()
        {
            try
            {
                var directory = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var temporary = _path + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(Data(), true));
                File.Copy(temporary, _path, true);
                File.Delete(temporary);
                return true;
            }
            catch (Exception exception)
            {
                StudioLog.Warning("Could not save the tool state to '" + _path + "': " + exception.Message);
                return false;
            }
        }

        /// <summary>Forgets what is in memory so the next read comes from disk again.</summary>
        public void Reload()
        {
            _file = null;
        }

        private StudioToolStateFile Data()
        {
            if (_file != null)
            {
                return _file;
            }

            _file = Read();
            return _file;
        }

        private StudioToolStateFile Read()
        {
            if (!File.Exists(_path))
            {
                return new StudioToolStateFile();
            }

            try
            {
                var file = JsonUtility.FromJson<StudioToolStateFile>(File.ReadAllText(_path)) ?? new StudioToolStateFile();
                file.Normalize();
                return file;
            }
            catch (Exception exception)
            {
                StudioLog.Warning("The tool state file '" + _path + "' could not be read and was kept as .bad: " + exception.Message);
                try
                {
                    File.Copy(_path, _path + ".bad", true);
                }
                catch (Exception copyException)
                {
                    StudioLog.Warning("Could not keep a copy of the unreadable file: " + copyException.Message);
                }

                return new StudioToolStateFile();
            }
        }
    }
}
