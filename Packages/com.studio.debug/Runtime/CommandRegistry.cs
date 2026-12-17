#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>The commands available in the console. Names are case-insensitive and unique.</summary>
    public sealed class CommandRegistry
    {
        private readonly Dictionary<string, CommandInfo> _byName = new Dictionary<string, CommandInfo>(StringComparer.OrdinalIgnoreCase);

        public int Count => _byName.Count;

        /// <summary>Adds a command. Returns false, with the reason, when the name is taken or invalid.</summary>
        public bool TryRegister(CommandInfo command, out string error)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            error = null;
            if (!IsValidName(command.Name))
            {
                error = $"'{command.Name}' is not a valid command name. Use letters, digits, '_', '-' and '.'.";
                return false;
            }

            if (_byName.TryGetValue(command.Name, out var existing))
            {
                error = $"The command '{command.Name}' in {command.Source} repeats the one in {existing.Source}.";
                return false;
            }

            _byName.Add(command.Name, command);
            return true;
        }

        public CommandInfo Find(string name)
        {
            return name != null && _byName.TryGetValue(name, out var command) ? command : null;
        }

        /// <summary>All commands, sorted by name.</summary>
        public List<CommandInfo> GetAll()
        {
            var all = new List<CommandInfo>(_byName.Values);
            all.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return all;
        }

        /// <summary>Names that start with the prefix (case-insensitive), sorted.</summary>
        public List<string> Suggest(string prefix)
        {
            var result = new List<string>();
            var start = prefix ?? string.Empty;
            foreach (var name in _byName.Keys)
            {
                if (name.StartsWith(start, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(name);
                }
            }

            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        /// <summary>Longest text shared by every name in the list, used by Tab completion. Empty for an empty list.</summary>
        public static string CommonPrefix(IReadOnlyList<string> names)
        {
            if (names == null || names.Count == 0)
            {
                return string.Empty;
            }

            var prefix = names[0];
            for (var i = 1; i < names.Count && prefix.Length > 0; i++)
            {
                var length = 0;
                var name = names[i];
                var max = Math.Min(prefix.Length, name.Length);
                while (length < max && char.ToLowerInvariant(prefix[length]) == char.ToLowerInvariant(name[length]))
                {
                    length++;
                }

                prefix = prefix.Substring(0, length);
            }

            return prefix;
        }

        public static bool IsValidName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            foreach (var character in name)
            {
                var valid = (character >= 'a' && character <= 'z')
                            || (character >= 'A' && character <= 'Z')
                            || (character >= '0' && character <= '9')
                            || character == '_' || character == '-' || character == '.';
                if (!valid)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
#endif
