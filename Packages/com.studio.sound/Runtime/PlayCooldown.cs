using System.Collections.Generic;

namespace Studio.Runtime.Sound
{
    /// <summary>Remembers when each key last played so a sound can be limited to once every N seconds.</summary>
    public sealed class PlayCooldown<TKey>
    {
        private readonly Dictionary<TKey, float> _lastPlayed = new Dictionary<TKey, float>();

        /// <summary>
        /// True and records the time when <paramref name="key"/> may play now; false while it is still cooling down.
        /// A cooldown of 0 or less always allows it.
        /// </summary>
        public bool TryPlay(TKey key, float now, float cooldownSeconds)
        {
            if (cooldownSeconds > 0f && _lastPlayed.TryGetValue(key, out var last) && now - last < cooldownSeconds)
            {
                return false;
            }

            _lastPlayed[key] = now;
            return true;
        }

        public void Clear() => _lastPlayed.Clear();
    }
}
