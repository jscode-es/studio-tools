namespace Studio.Editor.Modules.InteractionSystem
{
    public enum IssueSeverity
    {
        Info = 0,
        Warning = 1,
        Error = 2
    }

    /// <summary>One thing wrong (or worth knowing) about an interactable.</summary>
    public readonly struct InteractionIssue
    {
        public InteractionIssue(IssueSeverity severity, string message)
        {
            Severity = severity;
            Message = message;
        }

        public IssueSeverity Severity { get; }

        public string Message { get; }
    }
}
