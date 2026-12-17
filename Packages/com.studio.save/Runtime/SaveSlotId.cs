using System;
using System.Text;

namespace Studio.Runtime.Save
{
    /// <summary>
    /// The rules for slot names. A slot name becomes a file name, so it only allows letters, digits, '_' and '-': that
    /// keeps a name typed by a player or a console command from reaching other folders.
    /// </summary>
    public static class SaveSlotId
    {
        public const int MaxLength = 40;

        private static readonly string[] s_reserved =
        {
            "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
        };

        public static bool IsValid(string id, out string error)
        {
            if (string.IsNullOrEmpty(id))
            {
                error = "The slot name is empty.";
                return false;
            }

            if (id.Length > MaxLength)
            {
                error = $"The slot name is longer than {MaxLength} characters.";
                return false;
            }

            foreach (var character in id)
            {
                var allowed = (character >= 'a' && character <= 'z')
                              || (character >= 'A' && character <= 'Z')
                              || (character >= '0' && character <= '9')
                              || character == '_'
                              || character == '-';
                if (!allowed)
                {
                    error = "The slot name may only contain letters, digits, '_' and '-'.";
                    return false;
                }
            }

            if (Array.IndexOf(s_reserved, id.ToUpperInvariant()) >= 0)
            {
                error = $"'{id}' is a reserved name on Windows.";
                return false;
            }

            error = null;
            return true;
        }

        public static bool IsValid(string id) => IsValid(id, out _);

        /// <summary>Turns free text ("My save #1") into a valid name ("My_save_1"). Empty when nothing usable is left.</summary>
        public static string Sanitize(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            foreach (var character in text.Trim())
            {
                var allowed = (character >= 'a' && character <= 'z')
                              || (character >= 'A' && character <= 'Z')
                              || (character >= '0' && character <= '9')
                              || character == '-';
                builder.Append(allowed ? character : '_');
                if (builder.Length >= MaxLength)
                {
                    break;
                }
            }

            var result = builder.ToString().Trim('_');
            return IsValid(result) ? result : string.Empty;
        }
    }
}
