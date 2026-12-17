using System.Collections.Generic;
using System.Text;

namespace Studio.Editor.Modules.Localization
{
    /// <summary>
    /// Reads and writes CSV (RFC 4180): quoted fields, doubled quotes and line breaks inside a field. Spreadsheets in
    /// some languages save with ";" instead of ",", so the reader detects the delimiter.
    /// </summary>
    public static class CsvCodec
    {
        /// <summary>Picks the delimiter used by the first line: ",", ";" or a tab. A tie or no delimiter gives ",".</summary>
        public static char DetectDelimiter(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return ',';
            }

            var commas = 0;
            var semicolons = 0;
            var tabs = 0;
            var inQuotes = false;
            for (var i = text.Length > 0 && text[0] == '\uFEFF' ? 1 : 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (!inQuotes && (c == '\n' || c == '\r'))
                {
                    break;
                }
                else if (!inQuotes)
                {
                    if (c == ',')
                    {
                        commas++;
                    }
                    else if (c == ';')
                    {
                        semicolons++;
                    }
                    else if (c == '\t')
                    {
                        tabs++;
                    }
                }
            }

            if (semicolons > commas && semicolons >= tabs)
            {
                return ';';
            }

            if (tabs > commas && tabs > semicolons)
            {
                return '\t';
            }

            return ',';
        }

        /// <summary>Splits the text into rows of fields. Rows with no content at all are skipped.</summary>
        public static List<List<string>> Parse(string text, char delimiter)
        {
            var rows = new List<List<string>>();
            if (string.IsNullOrEmpty(text))
            {
                return rows;
            }

            var row = new List<string>();
            var field = new StringBuilder();
            var inQuotes = false;
            var fieldStarted = false;
            var i = text[0] == '\uFEFF' ? 1 : 0;

            for (; i < text.Length; i++)
            {
                var c = text[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        {
                            field.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        field.Append(c);
                    }

                    continue;
                }

                if (c == '"' && field.Length == 0 && !fieldStarted)
                {
                    inQuotes = true;
                    fieldStarted = true;
                }
                else if (c == delimiter)
                {
                    row.Add(field.ToString());
                    field.Length = 0;
                    fieldStarted = false;
                }
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    {
                        i++;
                    }

                    EndRow(rows, row, field, fieldStarted);
                    row = new List<string>();
                    field.Length = 0;
                    fieldStarted = false;
                }
                else
                {
                    field.Append(c);
                    fieldStarted = true;
                }
            }

            EndRow(rows, row, field, fieldStarted);
            return rows;
        }

        /// <summary>Writes the rows as CSV with Windows line breaks, quoting the fields that need it.</summary>
        public static string Write(IReadOnlyList<IReadOnlyList<string>> rows, char delimiter)
        {
            var builder = new StringBuilder();
            for (var r = 0; r < rows.Count; r++)
            {
                var row = rows[r];
                for (var c = 0; c < row.Count; c++)
                {
                    if (c > 0)
                    {
                        builder.Append(delimiter);
                    }

                    builder.Append(Escape(row[c], delimiter));
                }

                builder.Append("\r\n");
            }

            return builder.ToString();
        }

        private static void EndRow(List<List<string>> rows, List<string> row, StringBuilder field, bool fieldStarted)
        {
            if (row.Count == 0 && field.Length == 0 && !fieldStarted)
            {
                return;
            }

            row.Add(field.ToString());
            rows.Add(row);
        }

        private static string Escape(string value, char delimiter)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var needsQuotes = value.IndexOf(delimiter) >= 0
                              || value.IndexOf('"') >= 0
                              || value.IndexOf('\n') >= 0
                              || value.IndexOf('\r') >= 0
                              || value[0] == ' '
                              || value[value.Length - 1] == ' ';
            return needsQuotes ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
        }
    }
}
