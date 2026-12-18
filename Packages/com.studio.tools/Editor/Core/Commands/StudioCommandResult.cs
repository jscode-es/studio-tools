namespace Studio.Editor.Core
{
    public enum StudioCommandStatus
    {
        Success = 0,

        /// <summary>The command ran and found a problem, or could not finish.</summary>
        Failed = 1,

        /// <summary>The call was wrong: unknown or missing arguments, or a destructive command without <c>confirm</c>.</summary>
        InvalidUsage = 2,

        /// <summary>There is no such command, or what it was asked about does not exist.</summary>
        NotFound = 3
    }

    /// <summary>What a command answers: a status, one sentence for a person, and optional data for a script.</summary>
    public sealed class StudioCommandResult
    {
        private StudioCommandResult(StudioCommandStatus status, string message, object data)
        {
            Status = status;
            Message = message ?? string.Empty;
            Data = data;
        }

        public StudioCommandStatus Status { get; }

        public bool Success => Status == StudioCommandStatus.Success;

        public string Message { get; }

        /// <summary>Values for <see cref="StudioJson"/>: a <see cref="StudioRecord"/>, a list, a string, a number or null.</summary>
        public object Data { get; }

        public static StudioCommandResult Ok(string message, object data = null) => new StudioCommandResult(StudioCommandStatus.Success, message, data);

        public static StudioCommandResult Fail(string message, object data = null) => new StudioCommandResult(StudioCommandStatus.Failed, message, data);

        public static StudioCommandResult Usage(string message) => new StudioCommandResult(StudioCommandStatus.InvalidUsage, message, null);

        public static StudioCommandResult NotFound(string message) => new StudioCommandResult(StudioCommandStatus.NotFound, message, null);

        /// <summary>The whole result as one JSON object: <c>success</c>, <c>status</c>, <c>message</c> and <c>data</c>.</summary>
        public string ToJson()
        {
            return StudioJson.Write(new StudioRecord()
                .Add("success", Success)
                .Add("status", Status.ToString())
                .Add("message", Message)
                .Add("data", Data));
        }
    }
}
