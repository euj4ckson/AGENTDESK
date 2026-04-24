using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;

namespace PCHomeAgent.Infrastructure.Startup;

public sealed class StartupAppRunner
{
    private readonly ActionExecutor _actionExecutor;
    private readonly IAgentLogger _logger;

    public StartupAppRunner(ActionExecutor actionExecutor, IAgentLogger logger)
    {
        _actionExecutor = actionExecutor;
        _logger = logger;
    }

    public async Task RunAsync(IEnumerable<StartupAppConfig> startupApps, CancellationToken cancellationToken = default)
    {
        var orderedApps = startupApps
            .Where(app => app.Enabled)
            .OrderBy(app => app.DelaySeconds)
            .ToArray();

        if (orderedApps.Length == 0)
        {
            _logger.LogInfo("No enabled startup apps were configured.");
            return;
        }

        _logger.LogInfo($"Launching {orderedApps.Length} startup app(s).");

        var elapsedSeconds = 0;
        foreach (var startupApp in orderedApps)
        {
            var waitSeconds = Math.Max(0, startupApp.DelaySeconds - elapsedSeconds);
            if (waitSeconds > 0)
            {
                await Task.Delay(TimeSpan.FromSeconds(waitSeconds), cancellationToken);
            }

            elapsedSeconds = startupApp.DelaySeconds;

            await _actionExecutor.ExecuteSingleAsync(
                new ActionConfig
                {
                    Type = startupApp.Type,
                    Path = startupApp.Path,
                    Arguments = startupApp.Arguments,
                    Url = startupApp.Url,
                    SearchText = startupApp.SearchText
                },
                cancellationToken);
        }
    }
}
