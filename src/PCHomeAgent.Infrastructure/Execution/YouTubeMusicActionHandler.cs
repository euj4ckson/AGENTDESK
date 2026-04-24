using System.Diagnostics;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;

namespace PCHomeAgent.Infrastructure.Execution;

public sealed class YouTubeMusicActionHandler : IActionHandler
{
    private readonly IAgentLogger _logger;

    public YouTubeMusicActionHandler(IAgentLogger logger)
    {
        _logger = logger;
    }

    public ActionType ActionType => ActionType.OpenYouTubeMusic;

    public Task<ActionExecutionResult> ExecuteAsync(ActionConfig action, CancellationToken cancellationToken = default)
    {
        var targetUrl = BuildTargetUrl(action);
        if (targetUrl is null)
        {
            return Task.FromResult(new ActionExecutionResult(ActionType, false, "openYouTubeMusic requires a valid url or searchText."));
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = targetUrl,
            UseShellExecute = true
        });

        _logger.LogInfo($"Opened YouTube Music target '{targetUrl}'.");
        return Task.FromResult(new ActionExecutionResult(ActionType, true, $"Opened YouTube Music target '{targetUrl}'."));
    }

    private static string? BuildTargetUrl(ActionConfig action)
    {
        if (Uri.TryCreate(action.Url, UriKind.Absolute, out var directUri))
        {
            return directUri.ToString();
        }

        if (!string.IsNullOrWhiteSpace(action.SearchText))
        {
            return $"https://music.youtube.com/search?q={Uri.EscapeDataString(action.SearchText)}";
        }

        return null;
    }
}
