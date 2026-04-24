using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;
using PCHomeAgent.Core.SmartHome;

namespace PCHomeAgent.Infrastructure.Integration;

public sealed class HomeAssistantProvider : ISmartHomeProvider
{
    private readonly HttpClient _httpClient;
    private readonly IAgentLogger _logger;

    public HomeAssistantProvider(HttpClient httpClient, IAgentLogger logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public SmartHomeBridgeType BridgeType => SmartHomeBridgeType.HomeAssistant;

    public bool CanHandle(SmartHomeCommandAction action, AgentSettings settings)
    {
        return HasServiceCall(action) || HasWebhook(action);
    }

    public async Task<SmartHomeExecutionResult> ExecuteAsync(
        SmartHomeCommandAction action,
        AgentSettings settings,
        CancellationToken cancellationToken = default)
    {
        if (HasServiceCall(action))
        {
            var restResult = await ExecuteRestAsync(action, settings, cancellationToken);
            if (restResult.Succeeded || !HasWebhook(action) || !restResult.ShouldTryNextProvider)
            {
                return restResult;
            }
        }

        if (HasWebhook(action))
        {
            return await ExecuteWebhookAsync(action, settings, cancellationToken);
        }

        return new SmartHomeExecutionResult(
            BridgeType,
            false,
            "Home Assistant command requires either domain/service or webhookUrl.");
    }

    private async Task<SmartHomeExecutionResult> ExecuteRestAsync(
        SmartHomeCommandAction action,
        AgentSettings settings,
        CancellationToken cancellationToken)
    {
        if (!settings.HomeAssistant.Enabled)
        {
            return Unavailable("Home Assistant REST is disabled in the configuration.", hasWebhookFallback: HasWebhook(action));
        }

        if (!Uri.TryCreate(settings.HomeAssistant.BaseUrl, UriKind.Absolute, out var baseUri))
        {
            return new SmartHomeExecutionResult(
                BridgeType,
                false,
                "Home Assistant baseUrl is invalid.");
        }

        var token = ReadEnvironmentVariable(settings.HomeAssistant.TokenEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(token))
        {
            _logger.LogWarning(
                $"Home Assistant token is not available in environment variable '{settings.HomeAssistant.TokenEnvironmentVariable}'.");
            return Unavailable(
                $"Home Assistant token is missing in environment variable '{settings.HomeAssistant.TokenEnvironmentVariable}'.",
                hasWebhookFallback: HasWebhook(action));
        }

        var requestUri = BuildServiceUri(baseUri, action.Domain!, action.Service!);
        var payload = BuildServicePayload(action);
        var json = JsonSerializer.Serialize(payload);

        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, settings.HomeAssistant.ApiTimeoutSeconds)));

        try
        {
            using var response = await _httpClient.SendAsync(request, timeoutCts.Token);
            if (response.IsSuccessStatusCode)
            {
                var target = action.EntityId ?? "(no entity)";
                var success = $"Home Assistant REST executed '{action.Domain}.{action.Service}' for '{target}'.";
                _logger.LogInfo(success);
                return new SmartHomeExecutionResult(BridgeType, true, success);
            }

            var failure = $"Home Assistant REST returned {(int)response.StatusCode} {response.ReasonPhrase} for '{action.Domain}.{action.Service}'.";
            _logger.LogWarning(failure);
            return new SmartHomeExecutionResult(BridgeType, false, failure);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            var offline = $"Home Assistant REST timed out at '{settings.HomeAssistant.BaseUrl}'.";
            _logger.LogWarning(offline);
            return Unavailable(offline, hasWebhookFallback: HasWebhook(action));
        }
        catch (HttpRequestException exception)
        {
            var offline = $"Home Assistant REST is offline or unreachable at '{settings.HomeAssistant.BaseUrl}'.";
            _logger.LogWarning($"{offline} {exception.Message}");
            return Unavailable(offline, hasWebhookFallback: HasWebhook(action));
        }
    }

    private async Task<SmartHomeExecutionResult> ExecuteWebhookAsync(
        SmartHomeCommandAction action,
        AgentSettings settings,
        CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(action.WebhookUrl, UriKind.Absolute, out var webhookUri))
        {
            return new SmartHomeExecutionResult(BridgeType, false, "Home Assistant webhookUrl is invalid.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, webhookUri)
        {
            Content = new StringContent(action.Payload ?? string.Empty, Encoding.UTF8, action.ContentType)
        };

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, settings.HomeAssistant.WebhookTimeoutSeconds)));

        try
        {
            using var response = await _httpClient.SendAsync(request, timeoutCts.Token);
            if (response.IsSuccessStatusCode)
            {
                var success = $"Home Assistant webhook executed at '{webhookUri}'.";
                _logger.LogInfo(success);
                return new SmartHomeExecutionResult(BridgeType, true, success);
            }

            var failure = $"Home Assistant webhook returned {(int)response.StatusCode} {response.ReasonPhrase}.";
            _logger.LogWarning(failure);
            return new SmartHomeExecutionResult(BridgeType, false, failure);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            var offline = $"Home Assistant webhook timed out at '{webhookUri}'.";
            _logger.LogWarning(offline);
            return new SmartHomeExecutionResult(BridgeType, false, offline);
        }
        catch (HttpRequestException exception)
        {
            var offline = $"Home Assistant webhook is offline or unreachable at '{webhookUri}'.";
            _logger.LogWarning($"{offline} {exception.Message}");
            return new SmartHomeExecutionResult(BridgeType, false, offline);
        }
    }

    private static Uri BuildServiceUri(Uri baseUri, string domain, string service)
    {
        return new Uri(baseUri, $"/api/services/{domain.Trim()}/{service.Trim()}");
    }

    private static Dictionary<string, object?> BuildServicePayload(SmartHomeCommandAction action)
    {
        var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(action.EntityId))
        {
            payload["entity_id"] = action.EntityId;
        }

        foreach (var pair in action.Data)
        {
            payload[pair.Key] = ConvertValue(pair.Value);
        }

        return payload;
    }

    private static object? ConvertValue(string value)
    {
        if (bool.TryParse(value, out var booleanValue))
        {
            return booleanValue;
        }

        if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integerValue))
        {
            return integerValue;
        }

        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var doubleValue))
        {
            return doubleValue;
        }

        if (LooksLikeJson(value))
        {
            try
            {
                return JsonSerializer.Deserialize<JsonElement>(value);
            }
            catch (JsonException)
            {
                return value;
            }
        }

        return value;
    }

    private static bool LooksLikeJson(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var trimmed = value.TrimStart();
        return trimmed.StartsWith('{') ||
               trimmed.StartsWith('[') ||
               trimmed.StartsWith('"') ||
               string.Equals(trimmed, "null", StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasServiceCall(SmartHomeCommandAction action)
    {
        return !string.IsNullOrWhiteSpace(action.Domain) &&
               !string.IsNullOrWhiteSpace(action.Service);
    }

    private static bool HasWebhook(SmartHomeCommandAction action)
    {
        return !string.IsNullOrWhiteSpace(action.WebhookUrl);
    }

    private static string? ReadEnvironmentVariable(string? variableName)
    {
        return string.IsNullOrWhiteSpace(variableName)
            ? null
            : Environment.GetEnvironmentVariable(variableName);
    }

    private SmartHomeExecutionResult Unavailable(string message, bool hasWebhookFallback)
    {
        return new SmartHomeExecutionResult(
            BridgeType,
            false,
            message,
            shouldTryNextProvider: hasWebhookFallback);
    }
}
