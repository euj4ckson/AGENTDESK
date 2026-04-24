using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;

namespace PCHomeAgent.Core.Commands;

public sealed class CommandDispatcher
{
    private readonly ActionExecutor _actionExecutor;
    private readonly IAgentLogger _logger;

    public CommandDispatcher(ActionExecutor actionExecutor, IAgentLogger logger)
    {
        _actionExecutor = actionExecutor;
        _logger = logger;
    }

    public async Task<CommandExecutionResult> ExecuteAsync(AgentCommand command, CommandMatchMode matchMode, CancellationToken cancellationToken = default)
    {
        _logger.LogInfo($"Executing command '{command.Name}' via {matchMode}.");
        var results = await _actionExecutor.ExecuteAsync(command.Actions, cancellationToken);

        if (results.All(result => result.Succeeded))
        {
            _logger.LogInfo($"Command '{command.Name}' completed successfully.");
        }
        else
        {
            _logger.LogWarning($"Command '{command.Name}' completed with failures.");
        }

        return new CommandExecutionResult
        {
            CommandName = command.Name,
            MatchMode = matchMode,
            ActionResults = results
        };
    }
}
