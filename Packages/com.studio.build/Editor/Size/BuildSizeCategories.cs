using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>Groups assets by what they are, so a report can say "textures are 60 percent of the build".</summary>
    public static class BuildSizeCategories
    {
        public const string Textures = "Textures";
        public const string Meshes = "Meshes";
        public const string Audio = "Audio";
        public const string Video = "Video";
        public const string Animation = "Animation";
        public const string Shaders = "Shaders";
        public const string Materials = "Materials";
        public const string ScenesAndPrefabs = "Scenes and prefabs";
        public const string Fonts = "Fonts";
        public const string Scripts = "Scripts";
        public const string Data = "Data";
        public const string Other = "Other";

        private static readonly Dictionary<string, string> s_byType = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Texture", Textures }, { "Texture2D", Textures }, { "Texture3D", Textures }, { "Texture2DArray", Textures },
            { "Cubemap", Textures }, { "RenderTexture", Textures }, { "Sprite", Textures }, { "SpriteAtlas", Textures },
            { "Mesh", Meshes }, { "SkinnedMeshRenderer", Meshes },
            { "AudioClip", Audio }, { "AudioMixer", Audio },
            { "VideoClip", Video },
            { "AnimationClip", Animation }, { "AnimatorController", Animation }, { "RuntimeAnimatorController", Animation },
            { "Avatar", Animation },
            { "Shader", Shaders }, { "ComputeShader", Shaders }, { "ShaderVariantCollection", Shaders },
            { "Material", Materials },
            { "GameObject", ScenesAndPrefabs }, { "SceneAsset", ScenesAndPrefabs },
            { "Font", Fonts }, { "TMP_FontAsset", Fonts },
            { "MonoScript", Scripts },
            { "TextAsset", Data }, { "ScriptableObject", Data },
        };

        private static readonly Dictionary<string, string> s_byExtension = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { ".png", Textures }, { ".jpg", Textures }, { ".jpeg", Textures }, { ".tga", Textures }, { ".psd", Textures },
            { ".tif", Textures }, { ".tiff", Textures }, { ".exr", Textures }, { ".hdr", Textures }, { ".bmp", Textures },
            { ".gif", Textures }, { ".cubemap", Textures },
            { ".fbx", Meshes }, { ".obj", Meshes }, { ".blend", Meshes }, { ".dae", Meshes }, { ".3ds", Meshes },
            { ".wav", Audio }, { ".mp3", Audio }, { ".ogg", Audio }, { ".aif", Audio }, { ".aiff", Audio }, { ".flac", Audio },
            { ".mixer", Audio },
            { ".mp4", Video }, { ".mov", Video }, { ".webm", Video },
            { ".anim", Animation }, { ".controller", Animation }, { ".overridecontroller", Animation }, { ".playable", Animation },
            { ".shader", Shaders }, { ".shadergraph", Shaders }, { ".compute", Shaders }, { ".shadervariants", Shaders },
            { ".mat", Materials },
            { ".prefab", ScenesAndPrefabs }, { ".unity", ScenesAndPrefabs },
            { ".ttf", Fonts }, { ".otf", Fonts }, { ".fontsettings", Fonts },
            { ".cs", Scripts }, { ".dll", Scripts },
            { ".asset", Data }, { ".json", Data }, { ".txt", Data }, { ".bytes", Data }, { ".xml", Data }, { ".csv", Data },
        };

        /// <summary>
        /// The category of an asset. The type is checked first because it is the more precise one: an animation clip packed
        /// from an FBX file is animation, not a mesh.
        /// </summary>
        public static string Of(string path, string type)
        {
            var typeName = ShortTypeName(type);
            if (typeName.Length > 0 && s_byType.TryGetValue(typeName, out var byType))
            {
                return byType;
            }

            var extension = ExtensionOf(path);
            if (extension.Length > 0 && s_byExtension.TryGetValue(extension, out var byExtension))
            {
                return byExtension;
            }

            return Other;
        }

        /// <summary>"UnityEngine.Texture2D" becomes "Texture2D".</summary>
        public static string ShortTypeName(string type)
        {
            if (string.IsNullOrEmpty(type))
            {
                return string.Empty;
            }

            var dot = type.LastIndexOf('.');
            return dot >= 0 && dot < type.Length - 1 ? type.Substring(dot + 1) : type;
        }

        private static string ExtensionOf(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            var slash = path.LastIndexOfAny(new[] { '/', '\\' });
            var dot = path.LastIndexOf('.');
            return dot > slash && dot < path.Length - 1 ? path.Substring(dot) : string.Empty;
        }
    }
}
