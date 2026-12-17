using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.AnimationTools
{
    /// <summary>The rig type a preset applies to the model files.</summary>
    public enum RigChoice
    {
        Keep,
        None,
        Generic,
        Humanoid
    }

    /// <summary>
    /// The animation import settings a studio wants for its model files: the rig type, and loop and root motion per clip
    /// name. The batch importer applies it to many FBX files at once.
    /// </summary>
    [CreateAssetMenu(fileName = "AnimationImportPreset", menuName = "Studio/Animation Import Preset")]
    public sealed class AnimationImportPreset : ScriptableObject
    {
        [Tooltip("The rig type to set. Keep leaves each file as it is.")]
        [SerializeField] private RigChoice _rig = RigChoice.Keep;

        [Tooltip("Applied to the clips no rule matches.")]
        [SerializeField] private Choice _defaultLoop = Choice.Keep;

        [Tooltip("Applied to the clips no rule matches. On keeps the character in place; Off keeps root motion.")]
        [SerializeField] private Choice _defaultInPlace = Choice.Keep;

        [SerializeField] private List<ClipImportRule> _rules = new List<ClipImportRule>();

        public RigChoice Rig => _rig;

        public Choice DefaultLoop => _defaultLoop;

        public Choice DefaultInPlace => _defaultInPlace;

        public IReadOnlyList<ClipImportRule> Rules => _rules;

        private void Reset()
        {
            _rules = new List<ClipImportRule>
            {
                new ClipImportRule { NameContains = "idle, walk, run, sprint, jog, loop, swim, crouch", Loop = Choice.On, InPlace = Choice.Keep },
                new ClipImportRule { NameContains = "jump, attack, hit, hurt, die, death, land, roll, dodge, shoot, reload, throw, punch, kick", Loop = Choice.Off, InPlace = Choice.Keep }
            };
        }
    }
}
