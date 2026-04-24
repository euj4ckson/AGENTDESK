using PCHomeAgent.Core.Configuration;

namespace PCHomeAgent.Core.Execution;

public interface IActionHandler
{
    ActionType ActionType { get; }

    Task<ActionExecutionResult> ExecuteAsync(ActionConfig action, CancellationToken cancellationToken = default);
}
