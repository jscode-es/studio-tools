using System;
using System.Collections.Generic;

namespace Studio.Runtime.Save
{
    /// <summary>
    /// Upgrades a save by exactly one data version, from <see cref="FromVersion"/> to the next. Register one for every
    /// version you leave behind; they run in order until the save reaches the version the game uses now.
    /// </summary>
    public interface ISaveMigration
    {
        int FromVersion { get; }

        void Migrate(SaveFile file);
    }

    /// <summary>A migration written as a lambda: <c>new DelegateSaveMigration(1, file =&gt; ...)</c>.</summary>
    public sealed class DelegateSaveMigration : ISaveMigration
    {
        private readonly Action<SaveFile> _migrate;

        public DelegateSaveMigration(int fromVersion, Action<SaveFile> migrate)
        {
            FromVersion = fromVersion;
            _migrate = migrate ?? throw new ArgumentNullException(nameof(migrate));
        }

        public int FromVersion { get; }

        public void Migrate(SaveFile file) => _migrate(file);
    }

    public static class SaveMigrator
    {
        /// <summary>
        /// Brings the file up to <paramref name="targetVersion"/>. A file from a newer game is refused, and so is one
        /// for which a step is missing. The file may be half-changed when a migration throws: do not use it then.
        /// </summary>
        public static bool TryMigrate(SaveFile file, int targetVersion, IReadOnlyList<ISaveMigration> migrations, out string error)
        {
            if (file.DataVersion > targetVersion)
            {
                error = $"The save was made by a newer version of the game (data version {file.DataVersion}; this game reads up to {targetVersion}).";
                return false;
            }

            while (file.DataVersion < targetVersion)
            {
                var step = FindStep(migrations, file.DataVersion);
                if (step == null)
                {
                    error = $"There is no migration from data version {file.DataVersion} to {file.DataVersion + 1}.";
                    return false;
                }

                try
                {
                    step.Migrate(file);
                }
                catch (Exception exception)
                {
                    error = $"The migration from data version {file.DataVersion} failed: {exception.Message}";
                    return false;
                }

                file.DataVersion++;
            }

            error = null;
            return true;
        }

        private static ISaveMigration FindStep(IReadOnlyList<ISaveMigration> migrations, int fromVersion)
        {
            for (var i = 0; i < migrations.Count; i++)
            {
                if (migrations[i].FromVersion == fromVersion)
                {
                    return migrations[i];
                }
            }

            return null;
        }
    }
}
