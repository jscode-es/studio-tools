using System.Collections.Generic;
using System.Text;

namespace Studio.Editor.Core
{
    /// <summary>How serious a message shown at the top of an Inspector is.</summary>
    public enum StudioMessageSeverity
    {
        /// <summary>Good to know, nothing is wrong.</summary>
        Info = 0,

        /// <summary>It will probably not do what the user expects.</summary>
        Warning = 1,

        /// <summary>It cannot work like this.</summary>
        Error = 2,
    }

    /// <summary>One message of an Inspector report.</summary>
    public readonly struct StudioInspectorMessage
    {
        public StudioInspectorMessage(StudioMessageSeverity severity, string text)
        {
            Severity = severity;
            Text = text ?? string.Empty;
        }

        public StudioMessageSeverity Severity { get; }

        public string Text { get; }
    }

    /// <summary>
    /// The messages that a component's checks produce, in the order they were added. Plain C#: the checks of every
    /// component write into a report and the Inspector draws it, so the checks can be tested without an editor.
    /// </summary>
    public sealed class StudioInspectorReport
    {
        private readonly List<StudioInspectorMessage> _messages = new List<StudioInspectorMessage>();

        public IReadOnlyList<StudioInspectorMessage> Messages => _messages;

        public int Count => _messages.Count;

        public bool HasProblems
        {
            get
            {
                foreach (var message in _messages)
                {
                    if (message.Severity != StudioMessageSeverity.Info)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public StudioInspectorReport Info(string text)
        {
            return Add(StudioMessageSeverity.Info, text);
        }

        public StudioInspectorReport Warning(string text)
        {
            return Add(StudioMessageSeverity.Warning, text);
        }

        public StudioInspectorReport Error(string text)
        {
            return Add(StudioMessageSeverity.Error, text);
        }

        /// <summary>Adds a message when <paramref name="condition"/> is true.</summary>
        public StudioInspectorReport When(bool condition, StudioMessageSeverity severity, string text)
        {
            return condition ? Add(severity, text) : this;
        }

        public StudioInspectorReport Add(StudioMessageSeverity severity, string text)
        {
            if (!string.IsNullOrWhiteSpace(text))
            {
                _messages.Add(new StudioInspectorMessage(severity, text));
            }

            return this;
        }

        /// <summary>The most serious message first, then in the order they were added.</summary>
        public List<StudioInspectorMessage> Sorted()
        {
            var sorted = new List<StudioInspectorMessage>(_messages.Count);
            for (var severity = StudioMessageSeverity.Error; severity >= StudioMessageSeverity.Info; severity--)
            {
                foreach (var message in _messages)
                {
                    if (message.Severity == severity)
                    {
                        sorted.Add(message);
                    }
                }
            }

            return sorted;
        }

        /// <summary>
        /// A text that changes when a message does. The Inspector compares it to know whether to redraw, so that
        /// a message does not flicker while the checks run again.
        /// </summary>
        public string Signature()
        {
            var builder = new StringBuilder();
            foreach (var message in _messages)
            {
                builder.Append((int)message.Severity).Append(':').Append(message.Text).Append('\n');
            }

            return builder.ToString();
        }
    }
}
