using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.ProjectSetup
{
    public enum FolderState
    {
        /// <summary>The folder exists.</summary>
        Present,

        /// <summary>The folder does not exist and can be created.</summary>
        Missing,

        /// <summary>A file with the folder's name exists, so the folder cannot be created.</summary>
        Conflict,

        /// <summary>A parent folder is in conflict, so this folder cannot be created either.</summary>
        Blocked
    }

    /// <summary>The state of one folder of the structure.</summary>
    public sealed class FolderStatus
    {
        public FolderStatus(string path, FolderState state)
        {
            Path = path;
            State = state;

            var slash = path.LastIndexOf('/');
            ParentPath = slash < 0 ? null : path.Substring(0, slash);
            Name = slash < 0 ? path : path.Substring(slash + 1);
            Depth = 0;
            foreach (var character in path)
            {
                if (character == '/')
                {
                    Depth++;
                }
            }
        }

        /// <summary>Path relative to <c>Assets</c>.</summary>
        public string Path { get; }

        public string Name { get; }

        /// <summary>Parent path relative to <c>Assets</c>, or null for a top-level folder.</summary>
        public string ParentPath { get; }

        public int Depth { get; }

        public FolderState State { get; }
    }

    /// <summary>Result of comparing a definition with the project.</summary>
    public sealed class ProjectStructureReport
    {
        public ProjectStructureReport(IReadOnlyList<FolderStatus> items)
        {
            Items = items;
            foreach (var item in items)
            {
                switch (item.State)
                {
                    case FolderState.Present:
                        PresentCount++;
                        break;
                    case FolderState.Missing:
                        MissingCount++;
                        break;
                    default:
                        ProblemCount++;
                        break;
                }
            }
        }

        public IReadOnlyList<FolderStatus> Items { get; }

        public int PresentCount { get; }

        public int MissingCount { get; }

        /// <summary>Folders that cannot be created because of a file in the way.</summary>
        public int ProblemCount { get; }

        public bool IsComplete => MissingCount == 0 && ProblemCount == 0;
    }

    /// <summary>Compares a structure definition with the project. Pure logic: the project is queried through a delegate.</summary>
    public static class ProjectStructurePlanner
    {
        /// <param name="definition">Folders to check.</param>
        /// <param name="getState">Returns <see cref="FolderState.Present"/>, <see cref="FolderState.Missing"/> or
        /// <see cref="FolderState.Conflict"/> for a folder path relative to Assets.</param>
        public static ProjectStructureReport Analyze(ProjectStructureDefinition definition, Func<string, FolderState> getState)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (getState == null)
            {
                throw new ArgumentNullException(nameof(getState));
            }

            var states = new Dictionary<string, FolderState>(StringComparer.OrdinalIgnoreCase);
            var items = new List<FolderStatus>(definition.Folders.Count);

            foreach (var path in definition.Folders)
            {
                var slash = path.LastIndexOf('/');
                var parentBlocked = false;
                if (slash >= 0)
                {
                    var parentState = states[path.Substring(0, slash)];
                    parentBlocked = parentState == FolderState.Conflict || parentState == FolderState.Blocked;
                }

                var state = parentBlocked ? FolderState.Blocked : getState(path);
                states[path] = state;
                items.Add(new FolderStatus(path, state));
            }

            return new ProjectStructureReport(items);
        }
    }
}
