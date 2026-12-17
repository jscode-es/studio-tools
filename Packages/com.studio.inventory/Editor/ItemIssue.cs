namespace Studio.Editor.Modules.InventorySystem
{
    public enum ItemIssueSeverity
    {
        Info = 0,
        Warning = 1,
        Error = 2
    }

    /// <summary>One thing wrong (or worth knowing) about an item.</summary>
    public readonly struct ItemIssue
    {
        public ItemIssue(ItemIssueSeverity severity, string message)
        {
            Severity = severity;
            Message = message;
        }

        public ItemIssueSeverity Severity { get; }

        public string Message { get; }
    }
}
