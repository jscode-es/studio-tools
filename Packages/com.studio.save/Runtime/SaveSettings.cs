using UnityEngine;

namespace Studio.Runtime.Save
{
    /// <summary>
    /// Optional project settings of the Save System. When an asset named <see cref="ResourceName"/> exists in a
    /// Resources folder, <see cref="StudioSave"/> reads it; without it the defaults below apply (data version 1, plain
    /// JSON, no autosave).
    /// </summary>
    [CreateAssetMenu(fileName = ResourceName, menuName = "Studio/Save/Save Settings")]
    public sealed class SaveSettings : ScriptableObject
    {
        public const string ResourceName = "StudioSaveSettings";
        public const string DefaultFolder = "Saves";

        [Tooltip("The version of your game's save data. Raise it every time the data changes shape, and register a migration from the old version.")]
        [SerializeField, Min(1)]
        private int _dataVersion = 1;

        [Tooltip("Folder inside Application.persistentDataPath where the saves go.")]
        [SerializeField]
        private string _folderName = DefaultFolder;

        [Tooltip("Indent the JSON so a save can be read and diffed. Ignored when encrypting.")]
        [SerializeField]
        private bool _prettyPrint = true;

        [Tooltip("Encrypt the save files. The passphrase ships inside the game, so this stops casual editing, not a determined player.")]
        [SerializeField]
        private bool _encrypt;

        [SerializeField]
        private string _passphrase = string.Empty;

        [Tooltip("Save automatically while playing.")]
        [SerializeField]
        private bool _autosave;

        [Tooltip("Seconds between autosaves (counted in real time, also while the game is paused).")]
        [SerializeField, Min(10f)]
        private float _autosaveIntervalSeconds = 300f;

        [Tooltip("How many autosave slots to rotate through, oldest first.")]
        [SerializeField, Range(1, 10)]
        private int _autosaveSlots = 3;

        public int DataVersion => Mathf.Max(1, _dataVersion);

        public string FolderName => string.IsNullOrWhiteSpace(_folderName) ? DefaultFolder : _folderName.Trim();

        public bool PrettyPrint => _prettyPrint;

        public bool Encrypt => _encrypt;

        public string Passphrase => _passphrase;

        public bool Autosave => _autosave;

        public float AutosaveIntervalSeconds => Mathf.Max(10f, _autosaveIntervalSeconds);

        public int AutosaveSlots => Mathf.Clamp(_autosaveSlots, 1, 10);

        /// <summary>The settings asset in a Resources folder, or null when the project has none.</summary>
        public static SaveSettings Load() => Resources.Load<SaveSettings>(ResourceName);

        /// <summary>The passphrase to use, or null when the saves are not encrypted.</summary>
        public string EffectivePassphrase => _encrypt && !string.IsNullOrEmpty(_passphrase) ? _passphrase : null;
    }
}
