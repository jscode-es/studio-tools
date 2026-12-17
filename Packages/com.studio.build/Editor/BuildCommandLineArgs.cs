using System;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>Reads the Build Manager arguments of a Unity batch-mode command line.</summary>
    public static class BuildCommandLineArgs
    {
        public const string ProfileArgument = "-studioProfile";

        /// <summary>
        /// Finds the profile name, given as <c>-studioProfile "Windows Release"</c> or <c>-studioProfile=Windows Release</c>.
        /// </summary>
        public static bool TryGetProfileName(string[] args, out string profileName)
        {
            profileName = null;
            if (args == null)
            {
                return false;
            }

            for (var i = 0; i < args.Length; i++)
            {
                var argument = args[i];
                if (argument == null)
                {
                    continue;
                }

                if (string.Equals(argument, ProfileArgument, StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 < args.Length && !string.IsNullOrWhiteSpace(args[i + 1]))
                    {
                        profileName = args[i + 1].Trim();
                        return true;
                    }

                    return false;
                }

                var prefix = ProfileArgument + "=";
                if (argument.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    var value = argument.Substring(prefix.Length).Trim();
                    if (value.Length > 0)
                    {
                        profileName = value;
                        return true;
                    }

                    return false;
                }
            }

            return false;
        }
    }
}
