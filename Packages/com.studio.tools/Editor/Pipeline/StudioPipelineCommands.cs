using Studio.Editor.Core;
using Unity.Pipeline.Commands;

namespace Studio.Editor.Pipeline
{
    /// <summary>
    /// Studio in the Unity CLI. With the Unity Pipeline package installed, <c>unity command studio list</c> shows the Studio
    /// commands and <c>unity command studio run --id health.run</c> runs one; through <c>unity mcp</c> an AI agent sees them as
    /// the tools <c>studio_list</c>, <c>studio_describe</c> and <c>studio_run</c>. Every command is written once, as an
    /// <see cref="IStudioCommand"/>, and these three handlers only pass the call on and write the answer.
    /// </summary>
    internal static class StudioPipelineCommands
    {
        private const string Group = "studio";

        [CliCommand(Group, "list", "List the Studio commands with what they do and their arguments.", Effect = CommandEffect.ReadOnly)]
        internal static ExitCode List(
            CommandContext cmd,
            [CliArg("filter", "Only the commands whose id or description contains this text.")] string filter = "")
        {
            var line = string.IsNullOrEmpty(filter) ? string.Empty : "filter=" + StudioCommandArgs.Quote(filter);
            return Write(cmd, StudioCommands.Run("commands.list", line));
        }

        [CliCommand(Group, "describe", "Explain one Studio command: what it does, its effect and its arguments.", Effect = CommandEffect.ReadOnly)]
        internal static ExitCode Describe(
            CommandContext cmd,
            [CliArg("id", "The command id, for example health.run.", Required = true)] string id)
        {
            var commands = StudioCommands.Discover();
            var command = StudioCommands.Find(commands, id);
            if (command == null)
            {
                return Write(cmd, StudioCommands.Run(commands, id, string.Empty));
            }

            return Write(cmd, StudioCommandResult.Ok(StudioCommands.Describe(command), StudioCommandsListCommand.Describe(command)));
        }

        [CliCommand(Group, "run", "Run a Studio command. Use 'list' to see the ids. Destructive commands need confirm, or dry-run to preview.")]
        internal static ExitCode Run(
            CommandContext cmd,
            [CliArg("id", "The command id, for example health.run.", Required = true)] string id,
            [CliArg("args", "The arguments of the command as name=value pairs, for example \"check=studio.scenes\".")] string args = "",
            [CliArg("confirm", "Accept the effect of a destructive command.")] bool confirm = false,
            [CliArg("dry-run", "Preview a destructive command without changing anything.")] bool dryRun = false)
        {
            var line = args ?? string.Empty;
            if (confirm)
            {
                line += " --" + StudioCommandRequest.ConfirmName;
            }

            if (dryRun)
            {
                line += " --" + StudioCommandRequest.DryRunName;
            }

            return Write(cmd, StudioCommands.Run(id, line));
        }

        private static ExitCode Write(CommandContext cmd, StudioCommandResult result)
        {
            // data is JSON text, so a client reads it with any JSON parser whatever the shape of the command's answer.
            cmd.Result.Write(new
            {
                success = result.Success,
                status = result.Status.ToString(),
                message = result.Message,
                data = StudioJson.Write(result.Data)
            });

            if (result.Success)
            {
                return ExitCode.Success;
            }

            cmd.Log.Error(result.Message);
            switch (result.Status)
            {
                case StudioCommandStatus.InvalidUsage:
                    return ExitCode.InvalidUsage;
                case StudioCommandStatus.NotFound:
                    return ExitCode.NotFound;
                default:
                    return ExitCode.Failed;
            }
        }
    }
}
