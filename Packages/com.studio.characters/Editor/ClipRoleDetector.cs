using System.Collections.Generic;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>Finds the role of a clip from the words in its name ("Idle_01", "Hero@Walk", "Crouch Walk").</summary>
    public static class ClipRoleDetector
    {
        private static readonly Dictionary<string, ClipRole> s_words = new Dictionary<string, ClipRole>
        {
            { "idle", ClipRole.Idle },
            { "stand", ClipRole.Idle },
            { "walk", ClipRole.Walk },
            { "walking", ClipRole.Walk },
            { "run", ClipRole.Run },
            { "running", ClipRole.Run },
            { "jog", ClipRole.Run },
            { "jogging", ClipRole.Run },
            { "sprint", ClipRole.Run },
            { "sprinting", ClipRole.Run },
            { "jump", ClipRole.Jump },
            { "jumping", ClipRole.Jump },
            { "fall", ClipRole.Fall },
            { "falling", ClipRole.Fall },
            { "land", ClipRole.Land },
            { "landing", ClipRole.Land },
            { "attack", ClipRole.Attack },
            { "punch", ClipRole.Attack },
            { "kick", ClipRole.Attack },
            { "slash", ClipRole.Attack },
            { "swing", ClipRole.Attack },
            { "melee", ClipRole.Attack },
            { "hit", ClipRole.Hit },
            { "hurt", ClipRole.Hit },
            { "damage", ClipRole.Hit },
            { "impact", ClipRole.Hit },
            { "death", ClipRole.Death },
            { "die", ClipRole.Death },
            { "dying", ClipRole.Death },
            { "dead", ClipRole.Death },
            { "interact", ClipRole.Interact },
            { "pickup", ClipRole.Interact },
            { "open", ClipRole.Interact },
        };

        private static readonly HashSet<string> s_crouchWords = new HashSet<string> { "crouch", "crouching", "crouched", "sneak", "sneaking" };

        private static readonly HashSet<string> s_movingWords = new HashSet<string> { "walk", "walking", "move", "moving", "run", "running", "forward" };

        /// <summary>The role of a clip name. Other when nothing in the name says what it is.</summary>
        public static ClipRole Detect(string clipName)
        {
            var tokens = NameTokens.Split(clipName);
            var lower = new List<string>(tokens.Count);
            foreach (var token in tokens)
            {
                lower.Add(token.ToLowerInvariant());
            }

            var crouching = false;
            var moving = false;
            foreach (var word in lower)
            {
                crouching |= s_crouchWords.Contains(word);
                moving |= s_movingWords.Contains(word);
            }

            if (crouching)
            {
                return moving ? ClipRole.CrouchWalk : ClipRole.CrouchIdle;
            }

            foreach (var word in lower)
            {
                if (s_words.TryGetValue(word, out var role))
                {
                    return role;
                }
            }

            return ClipRole.Other;
        }
    }
}
