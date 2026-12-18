using System;
using System.Collections.Generic;
using System.Globalization;

namespace Studio.Editor.Core
{
    /// <summary>Lists the commands that can be run, with their arguments. It is how a script or an agent finds out what Studio offers.</summary>
    public sealed class StudioCommandsListCommand : IStudioCommand
    {
        private static readonly StudioCommandArgument[] s_arguments =
        {
            new StudioCommandArgument("filter", "Only the commands whose id or description contains this text.")
        };

        public string Id => "commands.list";

        public string Description => "Lists the Studio commands with what they do and their arguments.";

        public StudioCommandEffect Effect => StudioCommandEffect.ReadOnly;

        public IReadOnlyList<StudioCommandArgument> Arguments => s_arguments;

        public StudioCommandResult Execute(StudioCommandRequest request)
        {
            var filter = request.GetString("filter").Trim();
            var list = new List<object>();
            foreach (var command in StudioCommands.Discover())
            {
                if (filter.Length > 0
                    && command.Id.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0
                    && command.Description.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                list.Add(Describe(command));
            }

            return StudioCommandResult.Ok(list.Count + " command(s).", list);
        }

        /// <summary>The data of one command: id, description, effect and arguments.</summary>
        public static StudioRecord Describe(IStudioCommand command)
        {
            var arguments = new List<object>();
            if (command.Arguments != null)
            {
                for (var i = 0; i < command.Arguments.Count; i++)
                {
                    var argument = command.Arguments[i];
                    arguments.Add(new StudioRecord()
                        .Add("name", argument.Name)
                        .Add("description", argument.Description)
                        .Add("required", argument.Required)
                        .Add("default", argument.DefaultValue));
                }
            }

            return new StudioRecord()
                .Add("id", command.Id)
                .Add("description", command.Description)
                .Add("effect", command.Effect)
                .Add("arguments", arguments);
        }
    }

    /// <summary>Lists the registered Studio modules.</summary>
    public sealed class StudioModulesListCommand : IStudioCommand
    {
        private static readonly StudioCommandArgument[] s_arguments =
        {
            new StudioCommandArgument("category", "Only the modules of this category, for example Assets or QA & Debug.")
        };

        public string Id => "modules.list";

        public string Description => "Lists the Studio modules that are installed, with their category.";

        public StudioCommandEffect Effect => StudioCommandEffect.ReadOnly;

        public IReadOnlyList<StudioCommandArgument> Arguments => s_arguments;

        public StudioCommandResult Execute(StudioCommandRequest request)
        {
            var wanted = request.GetString("category").Trim();
            var list = new List<object>();
            var modules = StudioModuleRegistry.Default.Modules;
            for (var i = 0; i < modules.Count; i++)
            {
                var module = modules[i];
                var category = StudioCategories.Get(module.Category);
                if (wanted.Length > 0
                    && !string.Equals(category.DisplayName, wanted, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(module.Category.ToString(), wanted, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                list.Add(new StudioRecord()
                    .Add("id", module.Id)
                    .Add("name", module.DisplayName)
                    .Add("category", category.DisplayName)
                    .Add("description", module.Description));
            }

            return StudioCommandResult.Ok(list.Count + " module(s).", list);
        }
    }

    /// <summary>Runs the pre-build checks of every module, or one of them, and reports each result. It fails when a check fails.</summary>
    public sealed class StudioHealthRunCommand : IStudioCommand
    {
        private static readonly StudioCommandArgument[] s_arguments =
        {
            new StudioCommandArgument("check", "The id of one check. Without it every check runs.")
        };

        public string Id => "health.run";

        public string Description => "Runs the pre-build checks (Studio > QA and Debug > Health) and reports each result. Fails when a check fails or crashes.";

        public StudioCommandEffect Effect => StudioCommandEffect.ReadOnly;

        public IReadOnlyList<StudioCommandArgument> Arguments => s_arguments;

        public StudioCommandResult Execute(StudioCommandRequest request)
        {
            var wanted = request.GetString("check").Trim();
            var checks = StudioPreflightChecks.Discover();
            if (wanted.Length > 0)
            {
                checks = checks.FindAll(check => string.Equals(check.Id, wanted, StringComparison.Ordinal));
                if (checks.Count == 0)
                {
                    return StudioCommandResult.NotFound("There is no check '" + wanted + "'. Use health.run without arguments to see them all.");
                }
            }

            var runner = new StudioHealthRunner(checks);
            Run(runner);
            return Report(runner);
        }

        /// <summary>Runs every queued check to the end, one after another.</summary>
        public static void Run(StudioHealthRunner runner)
        {
            runner.StartAll();
            while (runner.Step())
            {
            }
        }

        public static StudioCommandResult Report(StudioHealthRunner runner)
        {
            var entries = new List<object>();
            for (var i = 0; i < runner.Entries.Count; i++)
            {
                var entry = runner.Entries[i];
                entries.Add(new StudioRecord()
                    .Add("id", entry.Check.Id)
                    .Add("title", entry.Check.Title)
                    .Add("status", entry.Status)
                    .Add("errors", entry.Result != null ? entry.Result.ErrorCount : 0)
                    .Add("warnings", entry.Result != null ? entry.Result.WarningCount : 0)
                    .Add("message", entry.Message)
                    .Add("canFix", entry.CanFix)
                    .Add("milliseconds", Math.Round(entry.Milliseconds, 1)));
            }

            var summary = runner.Summarize();
            var data = new StudioRecord()
                .Add("passed", summary.Passed)
                .Add("warnings", summary.Warnings)
                .Add("failed", summary.Failed)
                .Add("crashed", summary.Crashed)
                .Add("checks", entries);

            return summary.IsHealthy
                ? StudioCommandResult.Ok(summary.ToString(), data)
                : StudioCommandResult.Fail(summary.ToString(), data);
        }
    }

    /// <summary>Applies the repair of a check that offers one, then runs that check again.</summary>
    public sealed class StudioHealthFixCommand : IStudioCommand
    {
        private static readonly StudioCommandArgument[] s_arguments =
        {
            new StudioCommandArgument("check", "The id of the check to repair.", true)
        };

        public string Id => "health.fix";

        public string Description => "Applies the automatic repair of a pre-build check and runs the check again. With dry-run it only says what the repair is.";

        public StudioCommandEffect Effect => StudioCommandEffect.Additive;

        public IReadOnlyList<StudioCommandArgument> Arguments => s_arguments;

        public StudioCommandResult Execute(StudioCommandRequest request)
        {
            var id = request.GetString("check").Trim();
            var checks = StudioPreflightChecks.Discover().FindAll(check => string.Equals(check.Id, id, StringComparison.Ordinal));
            if (checks.Count == 0)
            {
                return StudioCommandResult.NotFound("There is no check '" + id + "'.");
            }

            var fix = checks[0] as IStudioPreflightFix;
            if (fix == null)
            {
                return StudioCommandResult.Fail("The check '" + id + "' has no automatic repair.");
            }

            if (request.DryRun)
            {
                return StudioCommandResult.Ok("Would apply: " + fix.FixLabel + ".", new StudioRecord().Add("check", id).Add("fix", fix.FixLabel));
            }

            var runner = new StudioHealthRunner(checks);
            var said = runner.Fix(id);
            while (runner.Step())
            {
            }

            var entry = runner.Find(id);
            var data = new StudioRecord()
                .Add("check", id)
                .Add("fix", fix.FixLabel)
                .Add("said", said)
                .Add("status", entry != null ? entry.Status : StudioHealthStatus.NotRun)
                .Add("message", entry != null ? entry.Message : string.Empty);

            return entry != null && !entry.HasProblems
                ? StudioCommandResult.Ok(said, data)
                : StudioCommandResult.Fail(said + " The check still reports problems.", data);
        }
    }

    /// <summary>Searches modules, settings, documentation, checks and commands, like the <c>studio:</c> provider of the Search window.</summary>
    public sealed class StudioSearchCommand : IStudioCommand
    {
        private static readonly StudioCommandArgument[] s_arguments =
        {
            new StudioCommandArgument("query", "Words to look for, all of which must match.", true),
            new StudioCommandArgument("limit", "The most results to return.", false, "20")
        };

        public string Id => "search";

        public string Description => "Searches the Studio modules, settings, documentation, checks and commands.";

        public StudioCommandEffect Effect => StudioCommandEffect.ReadOnly;

        public IReadOnlyList<StudioCommandArgument> Arguments => s_arguments;

        public StudioCommandResult Execute(StudioCommandRequest request)
        {
            var query = request.GetString("query");
            var limit = Math.Max(1, Math.Min(200, request.GetInt("limit", 20)));

            var entries = new List<StudioSearchEntry>();
            foreach (var source in StudioSearchSources.Discover())
            {
                foreach (var entry in source.GetEntries())
                {
                    entries.Add(entry);
                }
            }

            var found = StudioSearch.Filter(entries, query, limit);
            var list = new List<object>();
            for (var i = 0; i < found.Count; i++)
            {
                list.Add(new StudioRecord()
                    .Add("kind", found[i].Kind)
                    .Add("id", found[i].Id)
                    .Add("label", found[i].Label)
                    .Add("description", found[i].Description));
            }

            return StudioCommandResult.Ok(list.Count.ToString(CultureInfo.InvariantCulture) + " result(s).", list);
        }
    }
}
