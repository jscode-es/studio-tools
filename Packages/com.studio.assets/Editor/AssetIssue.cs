namespace Studio.Editor.Modules.AssetValidator
{
    public enum IssueSeverity
    {
        Error,
        Warning,
        Info
    }

    public enum AssetFixKind
    {
        /// <summary>Renames the asset. Its GUID does not change, so references keep working.</summary>
        Rename,

        /// <summary>Lowers the texture's import Max Size.</summary>
        SetTextureMaxSize,

        /// <summary>Turns texture compression on (Normal Quality).</summary>
        SetTextureCompressed,

        /// <summary>Sets one import setting required by an import template. See <see cref="AssetFix.Setting"/>.</summary>
        SetImportSetting
    }

    /// <summary>An automatic correction attached to an issue.</summary>
    public sealed class AssetFix
    {
        public AssetFix(AssetFixKind kind, string newName, int value, string description)
        {
            Kind = kind;
            NewName = newName;
            Value = value;
            Description = description;
        }

        public AssetFixKind Kind { get; }

        /// <summary>New asset name, without extension, for <see cref="AssetFixKind.Rename"/>.</summary>
        public string NewName { get; }

        /// <summary>Numeric argument, for example the Max Size.</summary>
        public int Value { get; }

        /// <summary>What the fix does, in one short sentence.</summary>
        public string Description { get; }

        /// <summary>The setting a <see cref="AssetFixKind.SetImportSetting"/> fix changes; <see cref="Value"/> is the number to set.</summary>
        public ImportSetting Setting { get; private set; }

        public static AssetFix Rename(string newName)
        {
            return new AssetFix(AssetFixKind.Rename, newName, 0, $"Rename to '{newName}'");
        }

        public static AssetFix TextureMaxSize(int size)
        {
            return new AssetFix(AssetFixKind.SetTextureMaxSize, null, size, $"Set Max Size to {size}");
        }

        public static AssetFix SetImportSetting(ImportSetting setting, int value)
        {
            return new AssetFix(
                AssetFixKind.SetImportSetting,
                null,
                value,
                $"Set {ImportSettingInfo.FullLabel(setting)} to {ImportSettingInfo.FormatValue(setting, value)}")
            {
                Setting = setting,
            };
        }

        public static AssetFix TextureCompressed()
        {
            return new AssetFix(AssetFixKind.SetTextureCompressed, null, 0, "Enable compression (Normal Quality)");
        }
    }

    /// <summary>A problem found in an asset.</summary>
    public sealed class AssetIssue
    {
        public AssetIssue(string assetPath, string ruleId, IssueSeverity severity, string message, AssetFix fix = null)
        {
            AssetPath = assetPath;
            RuleId = ruleId;
            Severity = severity;
            Message = message;
            Fix = fix;
        }

        /// <summary>Asset path such as <c>Assets/_Project/Art/Textures/T_Brick.png</c>.</summary>
        public string AssetPath { get; }

        /// <summary>Stable rule identifier, for example <c>naming.prefix</c>.</summary>
        public string RuleId { get; }

        public IssueSeverity Severity { get; }

        public string Message { get; }

        /// <summary>Automatic correction, or null when the issue has to be solved by hand.</summary>
        public AssetFix Fix { get; }

        public bool IsFixable => Fix != null;
    }
}
