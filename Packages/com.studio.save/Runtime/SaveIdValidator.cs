using System.Collections.Generic;

namespace Studio.Runtime.Save
{
    public enum SaveIdProblemKind
    {
        Missing,
        Duplicate,
    }

    public readonly struct SaveIdProblem
    {
        public SaveIdProblem(int index, SaveIdProblemKind kind)
        {
            Index = index;
            Kind = kind;
        }

        /// <summary>Position in the list that was checked.</summary>
        public int Index { get; }

        public SaveIdProblemKind Kind { get; }
    }

    /// <summary>Finds objects that cannot be saved reliably: no id, or an id already used by an earlier object.</summary>
    public static class SaveIdValidator
    {
        public static List<SaveIdProblem> Find(IReadOnlyList<string> ids)
        {
            var problems = new List<SaveIdProblem>();
            var seen = new HashSet<string>();
            for (var i = 0; i < ids.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(ids[i]))
                {
                    problems.Add(new SaveIdProblem(i, SaveIdProblemKind.Missing));
                }
                else if (!seen.Add(ids[i]))
                {
                    problems.Add(new SaveIdProblem(i, SaveIdProblemKind.Duplicate));
                }
            }

            return problems;
        }

        public static string NewId() => System.Guid.NewGuid().ToString("N");
    }
}
