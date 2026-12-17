using System;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>
    /// An import setting a template can require. The numbers are stored in project settings, so existing entries
    /// must never be renumbered: add new ones at the end.
    /// </summary>
    public enum ImportSetting
    {
        TextureType = 0,
        TextureMipmaps = 1,
        TextureSrgb = 2,
        TextureReadable = 3,
        TextureMaxSize = 4,
        TextureCompression = 5,
        TextureFilter = 6,
        ModelReadable = 10,
        ModelMeshCompression = 11,
        ModelAddCollider = 12,
        ModelImportCameras = 13,
        ModelImportLights = 14,
        AudioForceToMono = 20,
        AudioLoadType = 21,
        AudioCompressionFormat = 22,
    }

    public enum ImportValueKind
    {
        Toggle,
        Choice,
        Size,
    }

    /// <summary>
    /// What each <see cref="ImportSetting"/> is: the kind of asset it belongs to, its label and the values it accepts.
    /// Plain C#: Unity's own enums are mapped in <c>UnityImportSettings</c>, in the same order as the names here.
    /// </summary>
    public static class ImportSettingInfo
    {
        public const int MinTextureSize = 32;
        public const int MaxTextureSize = 16384;

        private static readonly string[] s_off = { "Off", "On" };
        private static readonly string[] s_textureTypes = { "Default", "Normal map", "Sprite", "Single channel" };
        private static readonly string[] s_textureCompression = { "None", "Low quality", "Normal quality", "High quality" };
        private static readonly string[] s_filter = { "Point", "Bilinear", "Trilinear" };
        private static readonly string[] s_meshCompression = { "Off", "Low", "Medium", "High" };
        private static readonly string[] s_loadType = { "Decompress on load", "Compressed in memory", "Streaming" };
        private static readonly string[] s_audioFormat = { "PCM", "Vorbis", "ADPCM" };

        public static AssetKind KindOf(ImportSetting setting)
        {
            var number = (int)setting;
            return number < 10 ? AssetKind.Texture : number < 20 ? AssetKind.Model : AssetKind.Audio;
        }

        public static string LabelOf(ImportSetting setting)
        {
            switch (setting)
            {
                case ImportSetting.TextureType: return "Texture type";
                case ImportSetting.TextureMipmaps: return "Generate mip maps";
                case ImportSetting.TextureSrgb: return "sRGB (color texture)";
                case ImportSetting.TextureReadable: return "Read/Write";
                case ImportSetting.TextureMaxSize: return "Max size";
                case ImportSetting.TextureCompression: return "Compression";
                case ImportSetting.TextureFilter: return "Filter mode";
                case ImportSetting.ModelReadable: return "Read/Write";
                case ImportSetting.ModelMeshCompression: return "Mesh compression";
                case ImportSetting.ModelAddCollider: return "Generate colliders";
                case ImportSetting.ModelImportCameras: return "Import cameras";
                case ImportSetting.ModelImportLights: return "Import lights";
                case ImportSetting.AudioForceToMono: return "Force to mono";
                case ImportSetting.AudioLoadType: return "Load type";
                case ImportSetting.AudioCompressionFormat: return "Compression format";
                default: return setting.ToString();
            }
        }

        public static ImportValueKind ValueKindOf(ImportSetting setting)
        {
            if (setting == ImportSetting.TextureMaxSize)
            {
                return ImportValueKind.Size;
            }

            return Choices(setting) == s_off ? ImportValueKind.Toggle : ImportValueKind.Choice;
        }

        /// <summary>The names of the values of a toggle or a choice, in the order of their numbers. Empty for a size.</summary>
        public static string[] Choices(ImportSetting setting)
        {
            switch (setting)
            {
                case ImportSetting.TextureType: return s_textureTypes;
                case ImportSetting.TextureCompression: return s_textureCompression;
                case ImportSetting.TextureFilter: return s_filter;
                case ImportSetting.ModelMeshCompression: return s_meshCompression;
                case ImportSetting.AudioLoadType: return s_loadType;
                case ImportSetting.AudioCompressionFormat: return s_audioFormat;
                case ImportSetting.TextureMaxSize: return new string[0];
                default: return s_off;
            }
        }

        public static bool IsDefined(ImportSetting setting) => Enum.IsDefined(typeof(ImportSetting), setting);

        public static bool IsValid(ImportSetting setting, int value)
        {
            if (!IsDefined(setting))
            {
                return false;
            }

            if (setting == ImportSetting.TextureMaxSize)
            {
                return value >= MinTextureSize && value <= MaxTextureSize && (value & (value - 1)) == 0;
            }

            return value >= 0 && value < Choices(setting).Length;
        }

        public static string FormatValue(ImportSetting setting, int value)
        {
            if (!IsValid(setting, value))
            {
                return value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            return setting == ImportSetting.TextureMaxSize
                ? value.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : Choices(setting)[value];
        }

        /// <summary>The label with the kind of asset in front when two kinds share it, for example "Model: Read/Write".</summary>
        public static string FullLabel(ImportSetting setting) => KindOf(setting) + ": " + LabelOf(setting);
    }
}
