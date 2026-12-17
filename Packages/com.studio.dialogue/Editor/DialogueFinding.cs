using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Studio.Editor.Modules.Dialogue
{
    public enum DialogueSeverity
    {
        Info = 0,
        Warning = 1,
        Error = 2
    }

    /// <summary>One problem found in a dialogue or a quest, with the asset to open to fix it.</summary>
    public sealed class DialogueFinding
    {
        public DialogueFinding(DialogueSeverity severity, Object subject, string location, string message)
        {
            Severity = severity;
            Subject = subject;
            Location = location ?? string.Empty;
            Message = message ?? string.Empty;
        }

        public DialogueSeverity Severity { get; }

        /// <summary>The dialogue or quest asset.</summary>
        public Object Subject { get; }

        /// <summary>Where inside the asset, such as "node 'greeting'". Can be empty.</summary>
        public string Location { get; }

        public string Message { get; }

        public string SubjectName => Subject != null ? Subject.name : "(missing)";

        public override string ToString()
        {
            var builder = new StringBuilder(SubjectName);
            if (Location.Length > 0)
            {
                builder.Append(" > ").Append(Location);
            }

            return builder.Append(": ").Append(Message).ToString();
        }
    }

    /// <summary>Everything the validator found.</summary>
    public sealed class DialogueReport
    {
        private readonly List<DialogueFinding> _findings = new List<DialogueFinding>();

        public DialogueReport(int dialogueCount, int questCount)
        {
            DialogueCount = dialogueCount;
            QuestCount = questCount;
        }

        public int DialogueCount { get; }

        public int QuestCount { get; }

        public IReadOnlyList<DialogueFinding> Findings => _findings;

        public void Add(DialogueSeverity severity, Object subject, string location, string message)
        {
            _findings.Add(new DialogueFinding(severity, subject, location, message));
        }

        public int Count(DialogueSeverity severity)
        {
            var count = 0;
            for (var i = 0; i < _findings.Count; i++)
            {
                if (_findings[i].Severity == severity)
                {
                    count++;
                }
            }

            return count;
        }

        public int Count(Object subject)
        {
            var count = 0;
            for (var i = 0; i < _findings.Count; i++)
            {
                if (_findings[i].Subject == subject && _findings[i].Severity != DialogueSeverity.Info)
                {
                    count++;
                }
            }

            return count;
        }

        public string Summary()
        {
            return DialogueCount + " dialogue" + (DialogueCount == 1 ? string.Empty : "s") + " and "
                   + QuestCount + " quest" + (QuestCount == 1 ? string.Empty : "s") + " checked: "
                   + Count(DialogueSeverity.Error) + " error(s), " + Count(DialogueSeverity.Warning) + " warning(s).";
        }
    }
}
