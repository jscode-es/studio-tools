namespace Studio.Runtime.Items
{
    /// <summary>
    /// The rules for an item id: lowercase letters, digits, '_' and '-', like <c>iron_sword</c>. Ids are stored in
    /// saves, so they must never change once the game has shipped.
    /// </summary>
    public static class ItemIdRules
    {
        public static bool IsValid(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return false;
            }

            for (var i = 0; i < id.Length; i++)
            {
                var c = id[i];
                var allowed = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-';
                if (!allowed)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Trims and lowercases what a person typed (a console command, for example).</summary>
        public static string Normalise(string text)
        {
            return string.IsNullOrWhiteSpace(text) ? string.Empty : text.Trim().ToLowerInvariant();
        }

        /// <summary>Turns a display name like "Iron Sword" into a valid id like "iron_sword".</summary>
        public static string FromName(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                return string.Empty;
            }

            var builder = new System.Text.StringBuilder();
            var pendingSeparator = false;
            foreach (var raw in displayName.Trim().ToLowerInvariant())
            {
                var valid = (raw >= 'a' && raw <= 'z') || (raw >= '0' && raw <= '9');
                if (valid)
                {
                    if (pendingSeparator && builder.Length > 0)
                    {
                        builder.Append('_');
                    }

                    pendingSeparator = false;
                    builder.Append(raw);
                }
                else
                {
                    pendingSeparator = true;
                }
            }

            return builder.ToString();
        }
    }
}
