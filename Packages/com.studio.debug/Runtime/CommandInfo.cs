#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Reflection;
using System.Text;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>A command the console can run: a static method with its name, description and parameters.</summary>
    public sealed class CommandInfo
    {
        public CommandInfo(string name, string description, MethodInfo method)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Description = description ?? string.Empty;
            Method = method ?? throw new ArgumentNullException(nameof(method));
            Parameters = method.GetParameters();
        }

        public string Name { get; }

        public string Description { get; }

        public MethodInfo Method { get; }

        public ParameterInfo[] Parameters { get; }

        /// <summary>Where the command is defined, for example <c>MyGame.Cheats</c>.</summary>
        public string Source => Method.DeclaringType != null ? Method.DeclaringType.FullName : string.Empty;

        public int RequiredParameterCount
        {
            get
            {
                var count = 0;
                foreach (var parameter in Parameters)
                {
                    if (!parameter.HasDefaultValue)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>For example <c>give &lt;string item&gt; [int amount]</c>.</summary>
        public string Usage
        {
            get
            {
                var builder = new StringBuilder(Name);
                foreach (var parameter in Parameters)
                {
                    var text = CommandValueConverter.DescribeType(parameter.ParameterType) + " " + parameter.Name;
                    builder.Append(parameter.HasDefaultValue ? " [" + text + "]" : " <" + text + ">");
                }

                return builder.ToString();
            }
        }
    }
}
#endif
