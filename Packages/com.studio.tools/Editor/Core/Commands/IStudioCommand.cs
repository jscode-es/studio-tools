using System.Collections.Generic;

namespace Studio.Editor.Core
{
    /// <summary>What a command does to the project, so a caller (a person, a script or an AI agent) knows how careful to be.</summary>
    public enum StudioCommandEffect
    {
        /// <summary>Only reads. Safe to run any time.</summary>
        ReadOnly = 0,

        /// <summary>Adds or changes something, and can be undone or repeated without harm.</summary>
        Additive = 1,

        /// <summary>Deletes or overwrites something. It is refused unless <c>confirm=true</c> is given (<c>dry-run=true</c> previews it).</summary>
        Destructive = 2
    }

    /// <summary>One argument of a command, as shown in the help and checked before the command runs.</summary>
    public sealed class StudioCommandArgument
    {
        public StudioCommandArgument(string name, string description, bool required = false, string defaultValue = "")
        {
            Name = StudioCommandArgs.NormalizeName(name);
            Description = description ?? string.Empty;
            Required = required;
            DefaultValue = defaultValue ?? string.Empty;
        }

        /// <summary>Lowercase, with <c>-</c> between words.</summary>
        public string Name { get; }

        public string Description { get; }

        public bool Required { get; }

        /// <summary>Shown in the help when the argument is optional. Empty when there is none.</summary>
        public string DefaultValue { get; }
    }

    /// <summary>
    /// An operation of Studio that can be run without opening a window: from the Commands window, from the command line of
    /// a build machine, or by an AI agent through the Unity CLI. A package contributes commands by implementing this
    /// interface; they are discovered like <see cref="IStudioModule"/>.
    /// </summary>
    /// <remarks>
    /// Same rules as <see cref="IStudioModule"/>: public, non-abstract class with a public parameterless constructor.
    /// A command runs on the main thread, so it should do its work quickly and return the result, not open dialogs.
    /// A <see cref="StudioCommandEffect.Destructive"/> command must honour <see cref="StudioCommandRequest.DryRun"/>.
    /// </remarks>
    public interface IStudioCommand
    {
        /// <summary>Stable, unique and lowercase, with dots between words, for example <c>health.run</c>.</summary>
        string Id { get; }

        string Description { get; }

        StudioCommandEffect Effect { get; }

        IReadOnlyList<StudioCommandArgument> Arguments { get; }

        StudioCommandResult Execute(StudioCommandRequest request);
    }
}
