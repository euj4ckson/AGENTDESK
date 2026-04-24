using System.Diagnostics;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;

namespace PCHomeAgent.Infrastructure.Execution;

public sealed class OpenAppActionHandler : IActionHandler
{
    private readonly IAgentLogger _logger;

    public OpenAppActionHandler(IAgentLogger logger)
    {
        _logger = logger;
    }

    public ActionType ActionType => ActionType.OpenApp;

    public Task<ActionExecutionResult> ExecuteAsync(ActionConfig action, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(action.Path))
        {
            return Task.FromResult(new ActionExecutionResult(ActionType, false, "openApp requires a path."));
        }

        if (Path.IsPathRooted(action.Path) && !File.Exists(action.Path))
        {
            return Task.FromResult(new ActionExecutionResult(ActionType, false, $"Application path '{action.Path}' was not found."));
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = action.Path,
            Arguments = action.Arguments ?? string.Empty,
            UseShellExecute = true,
            WorkingDirectory = Path.GetDirectoryName(action.Path) ?? Environment.CurrentDirectory
        };

        Process.Start(startInfo);
        _logger.LogInfo($"Opened application '{action.Path}'.");

        return Task.FromResult(new ActionExecutionResult(ActionType, true, $"Opened application '{action.Path}'."));
    }
}
