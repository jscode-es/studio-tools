#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Globalization;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>Converts the words typed in the console into the parameter types a command can declare.</summary>
    public static class CommandValueConverter
    {
        public static bool IsSupported(Type type)
        {
            return type == typeof(string)
                   || type == typeof(bool)
                   || type == typeof(int)
                   || type == typeof(long)
                   || type == typeof(float)
                   || type == typeof(double)
                   || type.IsEnum;
        }

        /// <summary>Short name used in usage lines, for example <c>int</c> or <c>Easy|Normal|Hard</c>.</summary>
        public static string DescribeType(Type type)
        {
            if (type == typeof(string)) { return "string"; }
            if (type == typeof(bool)) { return "bool"; }
            if (type == typeof(int)) { return "int"; }
            if (type == typeof(long)) { return "long"; }
            if (type == typeof(float)) { return "float"; }
            if (type == typeof(double)) { return "double"; }
            return type.IsEnum ? string.Join("|", Enum.GetNames(type)) : type.Name;
        }

        public static bool TryConvert(string text, Type type, out object value, out string error)
        {
            value = null;
            error = null;

            if (type == typeof(string))
            {
                value = text;
                return true;
            }

            if (type == typeof(bool))
            {
                return TryConvertBool(text, out value, out error);
            }

            if (type == typeof(int))
            {
                if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                {
                    value = number;
                    return true;
                }

                error = $"'{text}' is not a whole number.";
                return false;
            }

            if (type == typeof(long))
            {
                if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                {
                    value = number;
                    return true;
                }

                error = $"'{text}' is not a whole number.";
                return false;
            }

            if (type == typeof(float))
            {
                if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                    && !float.IsNaN(number) && !float.IsInfinity(number))
                {
                    value = number;
                    return true;
                }

                error = $"'{text}' is not a number. Use a dot for decimals.";
                return false;
            }

            if (type == typeof(double))
            {
                if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                    && !double.IsNaN(number) && !double.IsInfinity(number))
                {
                    value = number;
                    return true;
                }

                error = $"'{text}' is not a number. Use a dot for decimals.";
                return false;
            }

            if (type.IsEnum)
            {
                return TryConvertEnum(text, type, out value, out error);
            }

            error = $"The type {type.Name} is not supported.";
            return false;
        }

        private static bool TryConvertBool(string text, out object value, out string error)
        {
            value = null;
            error = null;
            switch (text.Trim().ToLowerInvariant())
            {
                case "true":
                case "1":
                case "on":
                case "yes":
                    value = true;
                    return true;
                case "false":
                case "0":
                case "off":
                case "no":
                    value = false;
                    return true;
                default:
                    error = $"'{text}' is not true or false.";
                    return false;
            }
        }

        private static bool TryConvertEnum(string text, Type type, out object value, out string error)
        {
            value = null;
            error = null;

            // Enum.TryParse would also accept numbers outside the enum and comma lists; only accept declared names.
            foreach (var name in Enum.GetNames(type))
            {
                if (string.Equals(name, text, StringComparison.OrdinalIgnoreCase))
                {
                    value = Enum.Parse(type, name);
                    return true;
                }
            }

            error = $"'{text}' is not one of: {string.Join(", ", Enum.GetNames(type))}.";
            return false;
        }
    }
}
#endif
