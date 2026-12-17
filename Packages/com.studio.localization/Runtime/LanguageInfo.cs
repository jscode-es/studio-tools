namespace Studio.Runtime.Localization
{
    /// <summary>A language the game can be played in.</summary>
    public readonly struct LanguageInfo
    {
        public LanguageInfo(string code, string name)
        {
            Code = code ?? string.Empty;
            Name = string.IsNullOrEmpty(name) ? Code : name;
        }

        /// <summary>The culture code, for example "es" or "pt-BR".</summary>
        public string Code { get; }

        /// <summary>The name shown to the player, for example "Spanish (es)".</summary>
        public string Name { get; }
    }
}
