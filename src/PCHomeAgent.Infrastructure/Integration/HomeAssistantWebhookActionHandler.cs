using System.Net.Http;
using System.Text;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;

namespace PCHomeAgent.Infrastructure.Integration;

public sealed class HomeAssistantWebhookActionHandler : IActionHandler
{
    private readonly HttpClient _httpClient;
    private readonly IAgentLogger _logger;

    public HomeAssistantWebhookActionHandler(HttpClient httpClient, IAgentLogger logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public ActionType ActionType => ActionType.HomeAssistantWebhook;

    public async Task<ActionExecutionResult> ExecuteAsync(ActionConfig action, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(action.Url, UriKind.Absolute, out var uri))
        {
            return new ActionExecutionResult(ActionType, false, "homeAssistantWebhook requires a valid URL.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = new StringContent(action.Message ?? string.Empty, Encoding.UTF8, action.ContentType ?? "application/json")
        };

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInfo($"Home Assistant webhook sent to '{uri}'.");
                return new ActionExecutionResult(ActionType, true, $"Webhook accepted with status {(int)response.StatusCode}.");
            }

            var failure = $"Webhook to '{uri}' returned {(int)response.StatusCode} {response.ReasonPhrase}.";
            _logger.LogWarning(failure);
            return new ActionExecutionResult(ActionType, false, failure);
        }
        catch (HttpRequestException exception)
        {
            var offline = $"Home Assistant webhook is offline or unreachable at '{uri}'.";
            _logger.LogWarning($"{offline} {exception.Message}");
            return new ActionExecutionResult(ActionType, false, offline);
        }
    }
}
