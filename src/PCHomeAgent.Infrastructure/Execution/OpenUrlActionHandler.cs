using System.Diagnostics;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;

namespace PCHomeAgent.Infrastructure.Execution;

public sealed class OpenUrlActionHandler : IActionHandler
{
    private readonly IAgentLogger _logger;

    public OpenUrlActionHandler(IAgentLogger logger)
    {
        _logger = logger;
    }

    public ActionType ActionType => ActionType.OpenUrl;

    public Task<ActionExecutionResult> ExecuteAsync(ActionConfig action, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(action.Url, UriKind.Absolute, out var uri))
        {
            return Task.FromResult(new ActionExecutionResult(ActionType, false, "openUrl requires a valid absolute URL."));
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = uri.ToString(),
            UseShellExecute = true
        });

        _logger.LogInfo($"Opened URL '{uri}'.");
        return Task.FromResult(new ActionExecutionResult(ActionType, true, $"Opened URL '{uri}'."));
    }
}
