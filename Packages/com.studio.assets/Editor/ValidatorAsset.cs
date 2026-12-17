namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>Import settings of a texture, reduced to what the rules need.</summary>
    public sealed class TextureData
    {
        public TextureData(int maxSize, bool compressionOff, bool compressionExempt, bool isReadable)
        {
            MaxSize = maxSize;
            CompressionOff = compressionOff;
            CompressionExempt = compressionExempt;
            IsReadable = isReadable;
        }

        /// <summary>Import Max Size.</summary>
        public int MaxSize { get; }

        /// <summary>Compression is set to None.</summary>
        public bool CompressionOff { get; }

        /// <summary>Sprites, UI and cursors are legitimately kept uncompressed.</summary>
        public bool CompressionExempt { get; }

        public bool IsReadable { get; }
    }

    public sealed class ModelData
    {
        public ModelData(bool isReadable)
        {
            IsReadable = isReadable;
        }

        public bool IsReadable { get; }
    }

    /// <summary>The facts about one asset that the rules look at. Built from the AssetDatabase, or by hand in tests.</summary>
    public sealed class ValidatorAsset
    {
        public ValidatorAsset(string path, string name, string extension, AssetKind kind)
        {
            Path = path;
            Name = name;
            Extension = extension;
            Kind = kind;
        }

        public string Path { get; }

        /// <summary>File name without extension.</summary>
        public string Name { get; }

        public string Extension { get; }

        public AssetKind Kind { get; }

        public TextureData Texture { get; set; }

        public ModelData Model { get; set; }

        /// <summary>The import settings import templates can check. Null when the asset has no importer of a supported kind.</summary>
        public ImportSnapshot Import { get; set; }
    }
}
