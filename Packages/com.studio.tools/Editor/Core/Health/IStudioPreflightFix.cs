namespace Studio.Editor.Core
{
    /// <summary>
    /// Optional addition to an <see cref="IStudioPreflightCheck"/>: a check that can repair what it finds. The Health
    /// panel shows a button with <see cref="FixLabel"/> when the check reported problems, runs <see cref="Fix"/> after the
    /// user presses it, and runs the check again.
    /// </summary>
    /// <remarks>
    /// Implement it only for repairs that are safe to apply without asking again (the check's own report is the preview).
    /// Anything destructive belongs in the module's window, behind its own confirmation.
    /// </remarks>
    public interface IStudioPreflightFix
    {
        /// <summary>The button text, for example "Sync Build Settings".</summary>
        string FixLabel { get; }

        /// <summary>Applies the repair and returns a short sentence about what it did.</summary>
        string Fix();
    }
}
