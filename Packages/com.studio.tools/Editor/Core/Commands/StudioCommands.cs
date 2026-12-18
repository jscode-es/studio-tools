using System;
using System.Collections.Generic;
using System.Text;

namespace Studio.Editor.Core
{
    /// <summary>Finds the commands of the project and runs them, checking the call before any command code runs.</summary>
    public static class StudioCommands
    {
        /// <summary>New instances of every command, sorted by id. When two commands share an id the first one is kept.</summary>
        public static List<IStudioCommand> Discover()
        {
            var found = StudioTypeDiscovery.CreateInstances<IStudioCommand>(message => StudioLog.Warning("Command " + message));
            var commands = new List<IStudioCommand>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < found.Count; i++)
            {
                var command = found[i];
                if (!IsValidId(command.Id))
                {
                    StudioLog.Warning("Command '" + command.GetType().FullName + "' has an invalid id '" + command.Id + "' and was ignored.");
                    continue;
                }

                if (!ids.Add(command.Id))
                {
                    StudioLog.Warning("Command id '" + command.Id + "' is used twice. '" + command.GetType().FullName + "' was ignored.");
                    continue;
                }

                commands.Add(command);
            }

            commands.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return commands;
        }

        /// <summary>Lowercase words of letters, digits, <c>-</c> and <c>_</c>, joined by single dots.</summary>
        public static bool IsValidId(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return false;
            }

            var previousDot = true;
            for (var i = 0; i < id.Length; i++)
            {
                var c = id[i];
                if (c == '.')
                {
                    if (previousDot)
                    {
                        return false;
                    }

                    previousDot = true;
                    continue;
                }

                var allowed = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_';
                if (!allowed)
                {
                    return false;
                }

                previousDot = false;
            }

            return !previousDot;
        }

        public static IStudioCommand Find(IReadOnlyList<IStudioCommand> commands, string id)
        {
            if (commands == null || string.IsNullOrEmpty(id))
            {
                return null;
            }

            var wanted = id.Trim();
            for (var i = 0; i < commands.Count; i++)
            {
                if (string.Equals(commands[i].Id, wanted, StringComparison.OrdinalIgnoreCase))
                {
                    return commands[i];
                }
            }

            return null;
        }

        /// <summary>Runs a command by id with its arguments as one line of text. Never throws.</summary>
        public static StudioCommandResult Run(string id, string argumentsLine)
        {
            return Run(Discover(), id, argumentsLine);
        }

        public static StudioCommandResult Run(IReadOnlyList<IStudioCommand> commands, string id, string argumentsLine)
        {
            var command = Find(commands, id);
            if (command == null)
            {
                return StudioCommandResult.NotFound(UnknownMessage(commands, id));
            }

            if (!StudioCommandArgs.TryParse(argumentsLine, out var values, out var parseError))
            {
                return StudioCommandResult.Usage(parseError);
            }

            var problem = CheckArguments(command, values);
            if (problem != null)
            {
                return StudioCommandResult.Usage(problem);
            }

            var request = new StudioCommandRequest(command.Id, values);
            try
            {
                if (command.Effect == StudioCommandEffect.Destructive && !request.Confirm && !request.DryRun)
                {
                    return StudioCommandResult.Usage("'" + command.Id + "' is destructive. Run it again with confirm=true, or with dry-run=true to see what it would do.");
                }

                var result = command.Execute(request);
                return result ?? StudioCommandResult.Fail("The command '" + command.Id + "' returned no result.");
            }
            catch (StudioCommandUsageException exception)
            {
                return StudioCommandResult.Usage(exception.Message);
            }
            catch (Exception exception)
            {
                StudioLog.Exception("Command '" + command.Id + "' failed.", exception);
                return StudioCommandResult.Fail("The command '" + command.Id + "' failed: " + exception.Message);
            }
        }

        /// <summary>A sentence that says what is wrong with the arguments, or null when they are fine.</summary>
        public static string CheckArguments(IStudioCommand command, IReadOnlyDictionary<string, string> values)
        {
            var known = new HashSet<string>(StringComparer.Ordinal) { StudioCommandRequest.ConfirmName, StudioCommandRequest.DryRunName };
            var missing = new List<string>();
            var arguments = command.Arguments;
            if (arguments != null)
            {
                for (var i = 0; i < arguments.Count; i++)
                {
                    known.Add(arguments[i].Name);
                    if (arguments[i].Required && !values.ContainsKey(arguments[i].Name))
                    {
                        missing.Add(arguments[i].Name);
                    }
                }
            }

            if (missing.Count > 0)
            {
                return "Missing: " + string.Join(", ", missing) + ".";
            }

            var unknown = new List<string>();
            foreach (var pair in values)
            {
                if (!known.Contains(pair.Key))
                {
                    unknown.Add(pair.Key);
                }
            }

            if (unknown.Count > 0)
            {
                unknown.Sort(StringComparer.Ordinal);
                return "Unknown argument(s): " + string.Join(", ", unknown) + ".";
            }

            return null;
        }

        /// <summary>The help of a command: what it does, its effect and its arguments.</summary>
        public static string Describe(IStudioCommand command)
        {
            var builder = new StringBuilder();
            builder.Append(command.Id).Append(" - ").Append(command.Description).Append(" [").Append(command.Effect).Append(']');
            var arguments = command.Arguments;
            if (arguments != null)
            {
                for (var i = 0; i < arguments.Count; i++)
                {
                    var argument = arguments[i];
                    builder.Append("\n  ").Append(argument.Name).Append(argument.Required ? " (required)" : string.Empty);
                    if (argument.DefaultValue.Length > 0)
                    {
                        builder.Append(" (default " + argument.DefaultValue + ")");
                    }

                    builder.Append(": ").Append(argument.Description);
                }
            }

            if (command.Effect == StudioCommandEffect.Destructive)
            {
                builder.Append("\n  confirm: required, accepts the effect.\n  dry-run: previews without changing anything.");
            }

            return builder.ToString();
        }

        private static string UnknownMessage(IReadOnlyList<IStudioCommand> commands, string id)
        {
            var text = (id ?? string.Empty).Trim();
            var near = new List<string>();
            if (commands != null && text.Length > 0)
            {
                for (var i = 0; i < commands.Count && near.Count < 5; i++)
                {
                    if (commands[i].Id.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0
                        || text.IndexOf(commands[i].Id, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        near.Add(commands[i].Id);
                    }
                }
            }

            var message = "There is no command '" + text + "'.";
            return near.Count > 0 ? message + " Did you mean: " + string.Join(", ", near) + "?" : message + " List them with the list command.";
        }
    }
}
