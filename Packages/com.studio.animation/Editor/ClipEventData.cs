using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.AnimationTools
{
    /// <summary>One animation event of a clip, as plain data.</summary>
    public sealed class ClipEventData
    {
        public float Time { get; set; }

        public string Function { get; set; } = string.Empty;

        public string StringParameter { get; set; } = string.Empty;

        public float FloatParameter { get; set; }

        public int IntParameter { get; set; }

        /// <summary>The object parameter of the event, kept so editing an event does not lose it.</summary>
        public UnityEngine.Object ObjectParameter { get; set; }

        /// <summary>The event's SendMessageOptions as a number, kept for the same reason.</summary>
        public int MessageOptions { get; set; }

        public ClipEventData Clone()
        {
            return new ClipEventData
            {
                Time = Time,
                Function = Function,
                StringParameter = StringParameter,
                FloatParameter = FloatParameter,
                IntParameter = IntParameter,
                ObjectParameter = ObjectParameter,
                MessageOptions = MessageOptions
            };
        }
    }

    /// <summary>A problem in one event.</summary>
    public sealed class EventProblem
    {
        public EventProblem(int index, bool isError, string message)
        {
            Index = index;
            IsError = isError;
            Message = message;
        }

        public int Index { get; }

        public bool IsError { get; }

        public string Message { get; }
    }

    /// <summary>The checks of the event editor.</summary>
    public static class EventRules
    {
        private const float TimeTolerance = 0.0001f;

        public static List<EventProblem> Check(IReadOnlyList<ClipEventData> events, float clipLength)
        {
            var problems = new List<EventProblem>();
            for (var i = 0; i < events.Count; i++)
            {
                var item = events[i];
                if (string.IsNullOrWhiteSpace(item.Function))
                {
                    problems.Add(new EventProblem(i, true, "The event has no function name."));
                }

                if (item.Time < -TimeTolerance || item.Time > clipLength + TimeTolerance)
                {
                    problems.Add(new EventProblem(i, true, "The time " + item.Time.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " is outside the clip (0 to " + clipLength.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " seconds)."));
                }

                for (var j = 0; j < i; j++)
                {
                    var other = events[j];
                    if (other.Function == item.Function
                        && other.StringParameter == item.StringParameter
                        && other.IntParameter == item.IntParameter
                        && Math.Abs(other.FloatParameter - item.FloatParameter) < TimeTolerance
                        && Math.Abs(other.Time - item.Time) < TimeTolerance)
                    {
                        problems.Add(new EventProblem(i, false, "The same event is already at this time."));
                        break;
                    }
                }
            }

            return problems;
        }

        /// <summary>Events ordered by time, keeping the order of events with the same time.</summary>
        public static List<ClipEventData> Sorted(IEnumerable<ClipEventData> events)
        {
            var list = new List<ClipEventData>(events);
            var indexed = new List<KeyValuePair<int, ClipEventData>>(list.Count);
            for (var i = 0; i < list.Count; i++)
            {
                indexed.Add(new KeyValuePair<int, ClipEventData>(i, list[i]));
            }

            indexed.Sort((a, b) =>
            {
                var byTime = a.Value.Time.CompareTo(b.Value.Time);
                return byTime != 0 ? byTime : a.Key.CompareTo(b.Key);
            });

            var result = new List<ClipEventData>(indexed.Count);
            for (var i = 0; i < indexed.Count; i++)
            {
                result.Add(indexed[i].Value);
            }

            return result;
        }

        /// <summary>
        /// True when every word of the query appears, ignoring case, in the clip name or in the function name or string
        /// parameter of one of its events. An empty query matches everything.
        /// </summary>
        public static bool Matches(string query, string clipName, IEnumerable<ClipEventData> events)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return true;
            }

            var words = query.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var word in words)
            {
                if (Contains(clipName, word))
                {
                    continue;
                }

                var found = false;
                if (events != null)
                {
                    foreach (var item in events)
                    {
                        if (Contains(item.Function, word) || Contains(item.StringParameter, word))
                        {
                            found = true;
                            break;
                        }
                    }
                }

                if (!found)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool Contains(string text, string word)
        {
            return text != null && text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
