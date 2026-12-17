#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Text;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>
    /// The console without any screen: it keeps the logs, knows the commands and runs what is typed.
    /// The on-screen console is a thin layer over it, and tests drive it directly.
    /// </summary>
    public sealed class DebugConsoleService
    {
        private readonly CommandRegistry _registry;
        private readonly Func<float> _clock;

        public DebugConsoleService(CommandRegistry registry, ConsoleLogBuffer buffer, Func<float> clock = null)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            Buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
            History = new ConsoleHistory();
            _clock = clock ?? (() => 0f);
        }

        public ConsoleLogBuffer Buffer { get; }

        public ConsoleHistory History { get; }

        public CommandRegistry Registry => _registry;

        /// <summary>Adds a line to the console, as if it had been logged.</summary>
        public void Print(ConsoleLogLevel level, string message)
        {
            Buffer.Add(new ConsoleLogEntry(level, message, string.Empty, _clock()));
        }

        /// <summary>Runs a typed line: echoes it, then prints the command's result or the reason it could not run.</summary>
        public void Execute(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                return;
            }

            History.Add(line);
            Print(ConsoleLogLevel.Log, "> " + line.Trim());

            if (!CommandTokenizer.TryTokenize(line, out var tokens, out var error))
            {
                Print(ConsoleLogLevel.Error, error);
                return;
            }

            var name = tokens[0];
            if (name.Length == 0)
            {
                Print(ConsoleLogLevel.Error, "The command name is empty.");
                return;
            }

            var arguments = tokens.GetRange(1, tokens.Count - 1);

            if (string.Equals(name, "help", StringComparison.OrdinalIgnoreCase))
            {
                PrintHelp(arguments.Count > 0 ? arguments[0] : null);
                return;
            }

            if (string.Equals(name, "clear", StringComparison.OrdinalIgnoreCase))
            {
                Buffer.Clear();
                return;
            }

            var command = _registry.Find(name);
            if (command == null)
            {
                var suggestions = _registry.Suggest(name);
                Print(ConsoleLogLevel.Error, suggestions.Count > 0
                    ? $"Unknown command '{name}'. Did you mean: {string.Join(", ", suggestions)}?"
                    : $"Unknown command '{name}'. Type help to list the commands.");
                return;
            }

            var result = CommandInvoker.Invoke(command, arguments);
            Print(result.Success ? ConsoleLogLevel.Log : ConsoleLogLevel.Error, result.Message);
        }

        /// <summary>
        /// Tab completion. Completes the command name when it is unique, extends it to the shared prefix otherwise
        /// (listing the candidates), and leaves the line alone once arguments are being typed.
        /// </summary>
        public string Complete(string line)
        {
            var text = line ?? string.Empty;
            if (text.Length == 0 || text.IndexOfAny(new[] { ' ', '\t' }) >= 0)
            {
                return text;
            }

            var suggestions = _registry.Suggest(text);
            AddBuiltIn(suggestions, "help", text);
            AddBuiltIn(suggestions, "clear", text);
            suggestions.Sort(StringComparer.OrdinalIgnoreCase);

            if (suggestions.Count == 0)
            {
                return text;
            }

            if (suggestions.Count == 1)
            {
                return suggestions[0] + " ";
            }

            Print(ConsoleLogLevel.Log, string.Join("   ", suggestions));
            var common = CommandRegistry.CommonPrefix(suggestions);
            return common.Length > text.Length ? common : text;
        }

        private static void AddBuiltIn(List<string> suggestions, string name, string prefix)
        {
            if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && !suggestions.Exists(s => string.Equals(s, name, StringComparison.OrdinalIgnoreCase)))
            {
                suggestions.Add(name);
            }
        }

        private void PrintHelp(string commandName)
        {
            if (!string.IsNullOrEmpty(commandName))
            {
                var command = _registry.Find(commandName);
                if (command == null)
                {
                    Print(ConsoleLogLevel.Error, $"Unknown command '{commandName}'.");
                    return;
                }

                var text = command.Usage + (command.Description.Length > 0 ? "\n" + command.Description : string.Empty);
                Print(ConsoleLogLevel.Log, text);
                return;
            }

            var builder = new StringBuilder("Commands (help <name> for details):");
            builder.Append("\n  help [command]   Lists the commands.");
            builder.Append("\n  clear   Empties the console.");
            foreach (var command in _registry.GetAll())
            {
                builder.Append("\n  ").Append(command.Usage);
                if (command.Description.Length > 0)
                {
                    builder.Append("   ").Append(command.Description);
                }
            }

            Print(ConsoleLogLevel.Log, builder.ToString());
        }
    }
}
#endif
