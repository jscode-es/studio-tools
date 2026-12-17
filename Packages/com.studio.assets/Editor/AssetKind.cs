using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>Broad type of an asset, decided from its file extension.</summary>
    public enum AssetKind
    {
        Other,
        Texture,
        Material,
        Model,
        Audio,
        Prefab,
        Scene
    }

    public static class AssetKinds
    {
        private static readonly Dictionary<string, AssetKind> s_byExtension = new Dictionary<string, AssetKind>(StringComparer.OrdinalIgnoreCase)
        {
            { ".png", AssetKind.Texture },
            { ".jpg", AssetKind.Texture },
            { ".jpeg", AssetKind.Texture },
            { ".tga", AssetKind.Texture },
            { ".psd", AssetKind.Texture },
            { ".tif", AssetKind.Texture },
            { ".tiff", AssetKind.Texture },
            { ".exr", AssetKind.Texture },
            { ".hdr", AssetKind.Texture },
            { ".bmp", AssetKind.Texture },
            { ".mat", AssetKind.Material },
            { ".fbx", AssetKind.Model },
            { ".obj", AssetKind.Model },
            { ".blend", AssetKind.Model },
            { ".dae", AssetKind.Model },
            { ".wav", AssetKind.Audio },
            { ".mp3", AssetKind.Audio },
            { ".ogg", AssetKind.Audio },
            { ".aif", AssetKind.Audio },
            { ".aiff", AssetKind.Audio },
            { ".prefab", AssetKind.Prefab },
            { ".unity", AssetKind.Scene },
        };

        public static AssetKind FromExtension(string extension)
        {
            if (string.IsNullOrEmpty(extension))
            {
                return AssetKind.Other;
            }

            return s_byExtension.TryGetValue(extension, out var kind) ? kind : AssetKind.Other;
        }
    }
}
