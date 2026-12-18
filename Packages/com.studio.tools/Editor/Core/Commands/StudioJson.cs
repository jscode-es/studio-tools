using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Studio.Editor.Core
{
    /// <summary>
    /// An object with its keys in the order they were added, to be written as JSON. Unlike a dictionary it keeps the order,
    /// so the output of a command always reads the same way.
    /// </summary>
    public sealed class StudioRecord : IEnumerable<KeyValuePair<string, object>>
    {
        private readonly List<KeyValuePair<string, object>> _items = new List<KeyValuePair<string, object>>();

        public int Count => _items.Count;

        public StudioRecord Add(string key, object value)
        {
            _items.Add(new KeyValuePair<string, object>(key ?? string.Empty, value));
            return this;
        }

        public IEnumerator<KeyValuePair<string, object>> GetEnumerator() => _items.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();
    }

    /// <summary>
    /// Writes a small tree of values as compact JSON: <see cref="StudioRecord"/> for objects, any other sequence for arrays,
    /// and strings, booleans, numbers, enums and null. Plain C#, so the output of the commands is tested without Unity.
    /// </summary>
    public static class StudioJson
    {
        private const int MaxDepth = 24;

        public static string Write(object value)
        {
            var builder = new StringBuilder();
            WriteValue(builder, value, 0);
            return builder.ToString();
        }

        public static string Quote(string text)
        {
            var builder = new StringBuilder(text == null ? 2 : text.Length + 2);
            WriteString(builder, text ?? string.Empty);
            return builder.ToString();
        }

        private static void WriteValue(StringBuilder builder, object value, int depth)
        {
            if (value == null)
            {
                builder.Append("null");
                return;
            }

            if (depth > MaxDepth)
            {
                builder.Append("null");
                return;
            }

            switch (value)
            {
                case string text:
                    WriteString(builder, text);
                    return;
                case bool flag:
                    builder.Append(flag ? "true" : "false");
                    return;
                case int integer:
                    builder.Append(integer.ToString(CultureInfo.InvariantCulture));
                    return;
                case long number:
                    builder.Append(number.ToString(CultureInfo.InvariantCulture));
                    return;
                case float single:
                    WriteDouble(builder, single);
                    return;
                case double real:
                    WriteDouble(builder, real);
                    return;
                case Enum enumeration:
                    WriteString(builder, enumeration.ToString());
                    return;
                case StudioRecord record:
                    WriteRecord(builder, record, depth);
                    return;
                case IEnumerable sequence:
                    WriteArray(builder, sequence, depth);
                    return;
                default:
                    WriteString(builder, Convert.ToString(value, CultureInfo.InvariantCulture));
                    return;
            }
        }

        private static void WriteDouble(StringBuilder builder, double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                builder.Append("null");
                return;
            }

            builder.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        private static void WriteRecord(StringBuilder builder, StudioRecord record, int depth)
        {
            builder.Append('{');
            var first = true;
            foreach (var pair in record)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                first = false;
                WriteString(builder, pair.Key);
                builder.Append(':');
                WriteValue(builder, pair.Value, depth + 1);
            }

            builder.Append('}');
        }

        private static void WriteArray(StringBuilder builder, IEnumerable sequence, int depth)
        {
            builder.Append('[');
            var first = true;
            foreach (var item in sequence)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                first = false;
                WriteValue(builder, item, depth + 1);
            }

            builder.Append(']');
        }

        private static void WriteString(StringBuilder builder, string text)
        {
            builder.Append('"');
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                switch (c)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (c < ' ')
                        {
                            builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(c);
                        }

                        break;
                }
            }

            builder.Append('"');
        }
    }
}
