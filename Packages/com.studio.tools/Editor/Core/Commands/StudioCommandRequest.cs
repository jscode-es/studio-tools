using System;
using System.Collections.Generic;
using System.Globalization;

namespace Studio.Editor.Core
{
    /// <summary>Thrown by the readers of <see cref="StudioCommandRequest"/> when a value cannot be understood. The runner turns it into a usage error.</summary>
    public sealed class StudioCommandUsageException : Exception
    {
        public StudioCommandUsageException(string message)
            : base(message)
        {
        }
    }

    /// <summary>The arguments a command was called with, already split and with their names normalised.</summary>
    public sealed class StudioCommandRequest
    {
        public const string ConfirmName = "confirm";
        public const string DryRunName = "dry-run";

        private readonly IReadOnlyDictionary<string, string> _values;

        public StudioCommandRequest(string commandId, IReadOnlyDictionary<string, string> values)
        {
            CommandId = commandId ?? string.Empty;
            _values = values ?? new Dictionary<string, string>();
        }

        public string CommandId { get; }

        public IReadOnlyDictionary<string, string> Values => _values;

        /// <summary>The caller accepts the effect of a destructive command.</summary>
        public bool Confirm => GetBool(ConfirmName, false);

        /// <summary>The caller only wants to know what the command would do. Nothing may be changed.</summary>
        public bool DryRun => GetBool(DryRunName, false);

        public bool Has(string name)
        {
            return _values.ContainsKey(StudioCommandArgs.NormalizeName(name));
        }

        public string GetString(string name, string defaultValue = "")
        {
            return _values.TryGetValue(StudioCommandArgs.NormalizeName(name), out var value) ? value : defaultValue;
        }

        public int GetInt(string name, int defaultValue)
        {
            if (!_values.TryGetValue(StudioCommandArgs.NormalizeName(name), out var text))
            {
                return defaultValue;
            }

            if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            {
                throw new StudioCommandUsageException("'" + name + "' must be a whole number, not '" + text + "'.");
            }

            return value;
        }

        public bool GetBool(string name, bool defaultValue)
        {
            if (!_values.TryGetValue(StudioCommandArgs.NormalizeName(name), out var text))
            {
                return defaultValue;
            }

            switch (text.Trim().ToLowerInvariant())
            {
                case "true":
                case "1":
                case "yes":
                case "on":
                    return true;
                case "false":
                case "0":
                case "no":
                case "off":
                    return false;
                default:
                    throw new StudioCommandUsageException("'" + name + "' must be true or false, not '" + text + "'.");
            }
        }
    }
}
