using PCHomeAgent.Core.Execution;

namespace PCHomeAgent.Core.Commands;

public sealed class CommandExecutionResult
{
    public required string CommandName { get; init; }

    public required CommandMatchMode MatchMode { get; init; }

    public required IReadOnlyList<ActionExecutionResult> ActionResults { get; init; }

    public bool Succeeded => ActionResults.Count > 0 && ActionResults.All(result => result.Succeeded);
}
