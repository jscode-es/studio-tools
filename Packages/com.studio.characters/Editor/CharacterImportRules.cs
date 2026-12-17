using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>How a character model is imported. An asset, so the whole team imports characters the same way.</summary>
    [CreateAssetMenu(fileName = "CharacterImportRules", menuName = "Studio/Characters/Import Rules")]
    public sealed class CharacterImportRules : ScriptableObject
    {
        [Header("Rig")]
        [Tooltip("Auto tries Humanoid first and falls back to Generic when Unity cannot map the bones.")]
        public RigKind Rig = RigKind.Auto;

        [Header("Model")]
        [Tooltip("Use the unit of the file (a Blender metre stays a metre).")]
        public bool UseFileScale = true;

        [Tooltip("Extra scale on top of the file's.")]
        public float ScaleFactor = 1f;

        public bool ImportBlendShapes = true;
        public bool ImportCameras;
        public bool ImportLights;

        [Header("Animation")]
        public ModelImporterAnimationCompression Compression = ModelImporterAnimationCompression.Optimal;

        [Tooltip("In place: the clips do not move the character, the controller does. From clips: the animation moves it (root motion).")]
        public RootMotionMode RootMotion = RootMotionMode.InPlace;

        [Tooltip("Rename the clips to the studio convention (Walk_Forward) and give clips with a useless name the name of their file.")]
        public bool RenameClips = true;

        public const float DefaultMinHeight = 1.2f;
        public const float DefaultMaxHeight = 2.4f;

        [Header("Validation")]
        [Tooltip("A humanoid outside this height range (in metres) probably has a wrong scale.")]
        public float MinHumanHeight = DefaultMinHeight;

        public float MaxHumanHeight = DefaultMaxHeight;
    }

    public enum RigKind
    {
        Auto,
        Humanoid,
        Generic,
    }

    public enum RootMotionMode
    {
        InPlace,
        FromClips,
    }
}
