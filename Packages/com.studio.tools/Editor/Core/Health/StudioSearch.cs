using System;
using System.Collections.Generic;

namespace Studio.Editor.Core
{
    public enum StudioSearchKind
    {
        Module,
        Setting,
        Documentation,
        Check,
        Command
    }

    /// <summary>One thing the global search can find and open.</summary>
    public sealed class StudioSearchEntry
    {
        public StudioSearchEntry(StudioSearchKind kind, string id, string label, string description, string keywords = "")
        {
            Kind = kind;
            Id = id ?? string.Empty;
            Label = label ?? string.Empty;
            Description = description ?? string.Empty;
            Keywords = keywords ?? string.Empty;
        }

        public StudioSearchKind Kind { get; }

        /// <summary>Unique inside its kind, and what <see cref="IStudioSearchSource.Execute"/> receives.</summary>
        public string Id { get; }

        public string Label { get; }

        public string Description { get; }

        /// <summary>Extra words that should find the entry (a category, an alias).</summary>
        public string Keywords { get; }
    }

    /// <summary>
    /// Adds entries to the Studio search (the "studio:" provider in Unity's Search window). A module package implements it
    /// to expose its own commands or assets; the core discovers it like any other extension.
    /// </summary>
    public interface IStudioSearchSource
    {
        IEnumerable<StudioSearchEntry> GetEntries();

        /// <summary>Opens or runs an entry this source produced. Returns false when it could not.</summary>
        bool Execute(StudioSearchEntry entry);
    }

    /// <summary>Matching and ranking of search entries. Plain C#, so it is tested without the Search window.</summary>
    public static class StudioSearch
    {
        /// <summary>
        /// 0 when the entry does not match. Every word of the query must appear in the label, the keywords or the
        /// description; label hits count most, and a hit at the start of a word more than one in the middle.
        /// </summary>
        public static int Score(StudioSearchEntry entry, string query)
        {
            if (entry == null)
            {
                return 0;
            }

            var words = Split(query);
            if (words.Count == 0)
            {
                return 1;
            }

            var total = 0;
            for (var i = 0; i < words.Count; i++)
            {
                var word = words[i];
                var score = ScoreIn(entry.Label, word, 100, 60, 40);
                score = Math.Max(score, ScoreIn(entry.Keywords, word, 30, 25, 20));
                score = Math.Max(score, ScoreIn(entry.Description, word, 12, 10, 8));
                if (score == 0)
                {
                    return 0;
                }

                total += score;
            }

            return total;
        }

        public static List<StudioSearchEntry> Filter(IEnumerable<StudioSearchEntry> entries, string query, int limit = 50)
        {
            var scored = new List<KeyValuePair<int, StudioSearchEntry>>();
            foreach (var entry in entries)
            {
                var score = Score(entry, query);
                if (score > 0)
                {
                    scored.Add(new KeyValuePair<int, StudioSearchEntry>(score, entry));
                }
            }

            scored.Sort((a, b) =>
            {
                var byScore = b.Key.CompareTo(a.Key);
                if (byScore != 0)
                {
                    return byScore;
                }

                var byKind = a.Value.Kind.CompareTo(b.Value.Kind);
                return byKind != 0 ? byKind : string.Compare(a.Value.Label, b.Value.Label, StringComparison.OrdinalIgnoreCase);
            });

            var result = new List<StudioSearchEntry>();
            for (var i = 0; i < scored.Count && i < limit; i++)
            {
                result.Add(scored[i].Value);
            }

            return result;
        }

        private static int ScoreIn(string text, string word, int atStart, int atWordStart, int inside)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            var index = text.IndexOf(word, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                return 0;
            }

            if (index == 0)
            {
                return atStart;
            }

            var previous = text[index - 1];
            return previous == ' ' || previous == '-' || previous == '_' || previous == '.' ? atWordStart : inside;
        }

        private static List<string> Split(string query)
        {
            var words = new List<string>();
            if (string.IsNullOrWhiteSpace(query))
            {
                return words;
            }

            var parts = query.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            words.AddRange(parts);
            return words;
        }
    }
}
