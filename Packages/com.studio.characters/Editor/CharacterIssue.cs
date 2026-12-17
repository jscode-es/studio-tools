namespace Studio.Editor.Modules.CharacterSetup
{
    public enum IssueSeverity
    {
        Info,
        Warning,
        Error,
    }

    /// <summary>One thing the validation found.</summary>
    public readonly struct CharacterIssue
    {
        public CharacterIssue(IssueSeverity severity, string message)
        {
            Severity = severity;
            Message = message;
        }

        public IssueSeverity Severity { get; }

        public string Message { get; }
    }
}
