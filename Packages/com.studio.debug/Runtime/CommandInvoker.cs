#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>What running a command produced: a message for the console and whether it worked.</summary>
    public readonly struct CommandResult
    {
        public CommandResult(bool success, string message)
        {
            Success = success;
            Message = message ?? string.Empty;
        }

        public bool Success { get; }

        public string Message { get; }
    }

    /// <summary>Runs a command with the words typed after its name.</summary>
    public static class CommandInvoker
    {
        public static CommandResult Invoke(CommandInfo command, IReadOnlyList<string> arguments)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var args = arguments ?? Array.Empty<string>();
            var parameters = command.Parameters;

            if (args.Count < command.RequiredParameterCount || args.Count > parameters.Length)
            {
                return new CommandResult(false, "Usage: " + command.Usage);
            }

            var values = new object[parameters.Length];
            for (var i = 0; i < parameters.Length; i++)
            {
                if (i < args.Count)
                {
                    if (!CommandValueConverter.TryConvert(args[i], parameters[i].ParameterType, out values[i], out var error))
                    {
                        return new CommandResult(false, $"Parameter '{parameters[i].Name}': {error} Usage: {command.Usage}");
                    }
                }
                else
                {
                    var fallback = parameters[i].DefaultValue;
                    var type = parameters[i].ParameterType;
                    values[i] = type.IsEnum && fallback != null && !type.IsInstanceOfType(fallback)
                        ? Enum.ToObject(type, fallback)
                        : fallback;
                }
            }

            try
            {
                var result = command.Method.Invoke(null, values);
                return new CommandResult(true, Format(result));
            }
            catch (TargetInvocationException exception)
            {
                var inner = exception.InnerException ?? exception;
                return new CommandResult(false, $"{command.Name} failed: {inner.GetType().Name}: {inner.Message}");
            }
            catch (Exception exception)
            {
                return new CommandResult(false, $"{command.Name} could not run: {exception.Message}");
            }
        }

        private static string Format(object result)
        {
            return result == null ? "OK" : Convert.ToString(result, CultureInfo.InvariantCulture);
        }
    }
}
#endif
