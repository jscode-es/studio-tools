using System;
using System.IO;
using System.Text;
using UnityEditor;

namespace Studio.Editor.Core
{
    /// <summary>
    /// Runs a Studio command from the command line of Unity, with no package needed: a build machine or a script calls
    /// <c>Unity -batchmode -projectPath ... -executeMethod Studio.Editor.Core.StudioBatch.Run -studio-command health.run</c>.
    /// The answer is written as JSON to the file of <c>-studio-output</c> (and always to the log), and the exit code of
    /// the editor says how it went: 0 success, 1 failed, 2 wrong usage, 3 not found.
    /// </summary>
    public static class StudioBatch
    {
        public const string CommandFlag = "-studio-command";
        public const string ArgumentsFlag = "-studio-args";
        public const string OutputFlag = "-studio-output";

        /// <summary>Reads the three flags from a command line. False when <c>-studio-command</c> is missing or has no value.</summary>
        public static bool TryRead(string[] commandLine, out string commandId, out string argumentsLine, out string outputPath)
        {
            commandId = string.Empty;
            argumentsLine = string.Empty;
            outputPath = string.Empty;
            if (commandLine == null)
            {
                return false;
            }

            var found = false;
            for (var i = 0; i < commandLine.Length - 1; i++)
            {
                if (string.Equals(commandLine[i], CommandFlag, StringComparison.OrdinalIgnoreCase))
                {
                    commandId = commandLine[i + 1];
                    found = commandId.Length > 0;
                }
                else if (string.Equals(commandLine[i], ArgumentsFlag, StringComparison.OrdinalIgnoreCase))
                {
                    argumentsLine = commandLine[i + 1];
                }
                else if (string.Equals(commandLine[i], OutputFlag, StringComparison.OrdinalIgnoreCase))
                {
                    outputPath = commandLine[i + 1];
                }
            }

            return found;
        }

        public static int ExitCodeOf(StudioCommandStatus status)
        {
            return (int)status;
        }

        /// <summary>The entry point for <c>-executeMethod</c>. It ends the editor with the exit code of the command.</summary>
        public static void Run()
        {
            int code;
            if (!TryRead(Environment.GetCommandLineArgs(), out var id, out var arguments, out var output))
            {
                StudioLog.Error("Pass the command with " + CommandFlag + " <id>, and its arguments with " + ArgumentsFlag + " \"name=value ...\". Use commands.list to see them.");
                code = ExitCodeOf(StudioCommandStatus.InvalidUsage);
            }
            else
            {
                var result = StudioCommands.Run(id, arguments);
                var json = result.ToJson();
                StudioLog.Info(id + ": " + result.Message);
                Console.WriteLine(json);
                WriteOutput(output, json);
                code = ExitCodeOf(result.Status);
            }

            EditorApplication.Exit(code);
        }

        private static void WriteOutput(string path, string json)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            try
            {
                var directory = Path.GetDirectoryName(Path.GetFullPath(path));
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(path, json, new UTF8Encoding(false));
            }
            catch (Exception exception)
            {
                StudioLog.Exception("The output file '" + path + "' could not be written.", exception);
            }
        }
    }
}
