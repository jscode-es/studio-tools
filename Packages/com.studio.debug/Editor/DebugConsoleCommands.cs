using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Runtime.Diagnostics;
using UnityEngine;

namespace Studio.Editor.Modules.DebugConsole
{
    /// <summary>Lists the commands of the running Debug Console (the ones marked with the console attribute in the game and in other Studio packages).</summary>
    public sealed class DebugConsoleListCommand : IStudioCommand
    {
        private static readonly StudioCommandArgument[] s_arguments =
        {
            new StudioCommandArgument("filter", "Only the commands whose name or description contains this text.")
        };

        public string Id => "console.list";

        public string Description => "Lists the Debug Console commands of the game that is running (Play Mode).";

        public StudioCommandEffect Effect => StudioCommandEffect.ReadOnly;

        public IReadOnlyList<StudioCommandArgument> Arguments => s_arguments;

        public StudioCommandResult Execute(StudioCommandRequest request)
        {
            var service = DebugConsoleCommandSupport.GetService(out var problem);
            if (service == null)
            {
                return StudioCommandResult.Fail(problem);
            }

            var filter = request.GetString("filter").Trim();
            var list = new List<object>();
            foreach (var command in service.Registry.GetAll())
            {
                if (filter.Length > 0
                    && command.Name.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0
                    && command.Description.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                list.Add(new StudioRecord()
                    .Add("name", command.Name)
                    .Add("description", command.Description)
                    .Add("parameters", command.Parameters.Length)
                    .Add("required", command.RequiredParameterCount)
                    .Add("source", command.Source));
            }

            return StudioCommandResult.Ok(list.Count + " console command(s).", list);
        }
    }

    /// <summary>Runs one line in the Debug Console of the game that is running, as if it had been typed there, and returns what the command answered.</summary>
    public sealed class DebugConsoleRunCommand : IStudioCommand
    {
        private static readonly StudioCommandArgument[] s_arguments =
        {
            new StudioCommandArgument("line", "What to type in the console, for example \"quest-start find-the-key\". Quote it as a whole.", true)
        };

        public string Id => "console.run";

        public string Description => "Runs a Debug Console command in the game that is running (Play Mode), for example to start a quest or change a flag while testing.";

        public StudioCommandEffect Effect => StudioCommandEffect.Additive;

        public IReadOnlyList<StudioCommandArgument> Arguments => s_arguments;

        public StudioCommandResult Execute(StudioCommandRequest request)
        {
            var service = DebugConsoleCommandSupport.GetService(out var problem);
            if (service == null)
            {
                return StudioCommandResult.Fail(problem);
            }

            var line = request.GetString("line").Trim();
            if (!CommandTokenizer.TryTokenize(line, out var tokens, out var error) || tokens.Count == 0)
            {
                return StudioCommandResult.Usage(string.IsNullOrEmpty(error) ? "The line is empty." : error);
            }

            var command = service.Registry.Find(tokens[0]);
            if (command == null)
            {
                return StudioCommandResult.NotFound("There is no console command '" + tokens[0] + "'. List them with console.list.");
            }

            if (request.DryRun)
            {
                return StudioCommandResult.Ok("Would run: " + line, new StudioRecord().Add("command", command.Name).Add("description", command.Description));
            }

            // Shown in the in-game console too, so what an agent did can be read there.
            service.Print(ConsoleLogLevel.Log, "> " + line);
            var result = CommandInvoker.Invoke(command, tokens.GetRange(1, tokens.Count - 1));
            service.Print(result.Success ? ConsoleLogLevel.Log : ConsoleLogLevel.Error, result.Message);

            return result.Success
                ? StudioCommandResult.Ok(result.Message, new StudioRecord().Add("command", command.Name))
                : StudioCommandResult.Fail(result.Message, new StudioRecord().Add("command", command.Name));
        }
    }

    internal static class DebugConsoleCommandSupport
    {
        public static DebugConsoleService GetService(out string problem)
        {
            problem = string.Empty;
            if (!Application.isPlaying)
            {
                problem = "The Debug Console only exists while the game runs. Enter Play Mode first.";
                return null;
            }

            var service = DebugConsoleHost.Service;
            if (service == null)
            {
                problem = "The Debug Console is turned off in its settings.";
            }

            return service;
        }
    }
}
