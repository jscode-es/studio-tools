using System.Collections.Generic;
using System.Text;

namespace Studio.Editor.Modules.ProjectSetup
{
    public enum CleanupActionKind
    {
        /// <summary>Moves an asset keeping its GUID, so every reference to it stays valid.</summary>
        Move,

        /// <summary>Sends an asset to the system Trash, from where it can be recovered.</summary>
        MoveToTrash
    }

    /// <summary>One change of a template cleanup. Paths are asset paths such as <c>Assets/Scenes</c>.</summary>
    public sealed class CleanupAction
    {
        private CleanupAction(CleanupActionKind kind, string source, string target, bool onlyIfEmpty)
        {
            Kind = kind;
            Source = source;
            Target = target;
            OnlyIfEmpty = onlyIfEmpty;
        }

        public CleanupActionKind Kind { get; }

        public string Source { get; }

        /// <summary>Destination asset path of a move, or null for a trash action.</summary>
        public string Target { get; }

        /// <summary>For a trash action on a folder: only trash it if nothing is left inside.</summary>
        public bool OnlyIfEmpty { get; }

        public string KindLabel => Kind == CleanupActionKind.Move ? "Move" : "Trash";

        public static CleanupAction Move(string source, string target)
        {
            return new CleanupAction(CleanupActionKind.Move, source, target, false);
        }

        public static CleanupAction Trash(string source, bool onlyIfEmpty = false)
        {
            return new CleanupAction(CleanupActionKind.MoveToTrash, source, null, onlyIfEmpty);
        }

        public string Describe()
        {
            if (Kind == CleanupActionKind.Move)
            {
                return $"{Source} -> {Target}";
            }

            return OnlyIfEmpty ? $"{Source} (only if it ends up empty)" : Source;
        }
    }

    /// <summary>What a template cleanup would change, computed without touching the project.</summary>
    public sealed class TemplateCleanupPlan
    {
        public TemplateCleanupPlan(IReadOnlyList<CleanupAction> actions, IReadOnlyList<string> skipped)
        {
            Actions = actions;
            Skipped = skipped;
        }

        public IReadOnlyList<CleanupAction> Actions { get; }

        /// <summary>Items left alone, each with the reason.</summary>
        public IReadOnlyList<string> Skipped { get; }

        public bool HasChanges => Actions.Count > 0;

        /// <summary>Plain text list of the changes, used in the confirmation dialog.</summary>
        public string Describe()
        {
            var text = new StringBuilder();
            foreach (var action in Actions)
            {
                text.Append(action.Kind == CleanupActionKind.Move ? "Move  " : "Trash  ");
                text.AppendLine(action.Describe());
            }

            if (Skipped.Count > 0)
            {
                text.AppendLine();
                text.AppendLine("Left as they are:");
                foreach (var item in Skipped)
                {
                    text.AppendLine(item);
                }
            }

            return text.ToString().TrimEnd();
        }
    }
}
