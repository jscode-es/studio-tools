#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Reflection;

namespace Studio.Runtime.Diagnostics
{
    /// <summary>Finds the methods marked with <see cref="StudioCommandAttribute"/> and registers them.</summary>
    public static class CommandDiscovery
    {
        private const BindingFlags MethodFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private static readonly string[] s_skippedAssemblyPrefixes =
        {
            "mscorlib", "System", "netstandard", "Microsoft", "Mono.", "Unity.", "UnityEngine", "UnityEditor",
            "nunit", "Newtonsoft", "Bee.", "ExCSS", "JetBrains", "Moq", "SyntaxTree", "ICSharpCode",
        };

        /// <summary>Registers every valid command found in the types. Problems are reported and the command is skipped.</summary>
        public static void Discover(IEnumerable<Type> types, CommandRegistry registry, Action<string> reportProblem)
        {
            if (types == null)
            {
                throw new ArgumentNullException(nameof(types));
            }

            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            foreach (var type in types)
            {
                if (type == null || type.IsGenericTypeDefinition)
                {
                    continue;
                }

                MethodInfo[] methods;
                try
                {
                    methods = type.GetMethods(MethodFlags);
                }
                catch (Exception exception) when (exception is TypeLoadException || exception is System.IO.FileNotFoundException)
                {
                    continue;
                }

                foreach (var method in methods)
                {
                    var attribute = (StudioCommandAttribute)Attribute.GetCustomAttribute(method, typeof(StudioCommandAttribute), false);
                    if (attribute != null)
                    {
                        Register(method, attribute, registry, reportProblem);
                    }
                }

                ReportInstanceCommands(type, reportProblem);
            }
        }

        private static void ReportInstanceCommands(Type type, Action<string> reportProblem)
        {
            if (reportProblem == null)
            {
                return;
            }

            MethodInfo[] instanceMethods;
            try
            {
                instanceMethods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            }
            catch (Exception exception) when (exception is TypeLoadException || exception is System.IO.FileNotFoundException)
            {
                return;
            }

            foreach (var method in instanceMethods)
            {
                if (Attribute.IsDefined(method, typeof(StudioCommandAttribute), false))
                {
                    reportProblem($"The command {type.FullName}.{method.Name} must be static.");
                }
            }
        }

        /// <summary>
        /// Assemblies currently loaded. Unity 6.4+ exposes <c>CurrentAssemblies</c>, which skips assemblies
        /// that are being unloaded; older versions fall back to the .NET AppDomain.
        /// </summary>
        private static IEnumerable<Assembly> GetLoadedAssemblies()
        {
#if UNITY_6000_4_OR_NEWER
            return UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies();
#else
            return AppDomain.CurrentDomain.GetAssemblies();
#endif
        }

        /// <summary>Types of every assembly loaded in the game, except system and Unity ones.</summary>
        public static List<Type> GetGameTypes()
        {
            var result = new List<Type>();
            foreach (var assembly in GetLoadedAssemblies())
            {
                if (assembly.IsDynamic || IsSkipped(assembly.GetName().Name))
                {
                    continue;
                }

                try
                {
                    result.AddRange(assembly.GetTypes());
                }
                catch (ReflectionTypeLoadException exception)
                {
                    foreach (var type in exception.Types)
                    {
                        if (type != null)
                        {
                            result.Add(type);
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>True for system, Unity and test assemblies, which never contain game commands.</summary>
        public static bool IsSkipped(string assemblyName)
        {
            if (string.IsNullOrEmpty(assemblyName) || assemblyName.EndsWith(".Tests", StringComparison.Ordinal))
            {
                return true;
            }

            foreach (var prefix in s_skippedAssemblyPrefixes)
            {
                if (assemblyName.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static void Register(MethodInfo method, StudioCommandAttribute attribute, CommandRegistry registry, Action<string> reportProblem)
        {
            var where = $"{method.DeclaringType?.FullName}.{method.Name}";

            if (method.IsGenericMethodDefinition)
            {
                reportProblem?.Invoke($"The command {where} cannot be generic.");
                return;
            }

            foreach (var parameter in method.GetParameters())
            {
                if (parameter.ParameterType.IsByRef || parameter.IsOut || !CommandValueConverter.IsSupported(parameter.ParameterType))
                {
                    reportProblem?.Invoke($"The command {where} has a parameter '{parameter.Name}' of an unsupported type ({parameter.ParameterType.Name}).");
                    return;
                }
            }

            var name = string.IsNullOrEmpty(attribute.Name) ? method.Name : attribute.Name;
            var command = new CommandInfo(name, attribute.Description, method);
            if (!registry.TryRegister(command, out var error))
            {
                reportProblem?.Invoke(error);
            }
        }
    }
}
#endif
