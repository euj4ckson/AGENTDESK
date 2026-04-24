using PCHomeAgent.Core.Configuration;

namespace PCHomeAgent.Core.Execution;

public sealed class ActionExecutor
{
    private readonly IReadOnlyDictionary<ActionType, IActionHandler> _handlers;
    private readonly IAgentLogger _logger;

    public ActionExecutor(IEnumerable<IActionHandler> handlers, IAgentLogger logger)
    {
        _handlers = handlers.ToDictionary(handler => handler.ActionType);
        _logger = logger;
    }

    public IReadOnlyCollection<ActionType> SupportedActionTypes => _handlers.Keys.ToArray();

    public async Task<IReadOnlyList<ActionExecutionResult>> ExecuteAsync(IEnumerable<ActionConfig> actions, CancellationToken cancellationToken = default)
    {
        var results = new List<ActionExecutionResult>();

        foreach (var action in actions)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await ExecuteSingleAsync(action, cancellationToken);
            results.Add(result);

            if (action.DelayAfterMs > 0)
            {
                await Task.Delay(action.DelayAfterMs, cancellationToken);
            }
        }

        return results;
    }

    public async Task<ActionExecutionResult> ExecuteSingleAsync(ActionConfig action, CancellationToken cancellationToken = default)
    {
        if (!_handlers.TryGetValue(action.Type, out var handler))
        {
            var unsupported = new ActionExecutionResult(action.Type, false, $"Action type '{action.Type}' is not supported.");
            _logger.LogWarning(unsupported.Message);
            return unsupported;
        }

        try
        {
            return await handler.ExecuteAsync(action, cancellationToken);
        }
        catch (Exception exception)
        {
            var failure = new ActionExecutionResult(action.Type, false, exception.Message);
            _logger.LogError($"Action '{action.Type}' failed.", exception);
            return failure;
        }
    }
}
