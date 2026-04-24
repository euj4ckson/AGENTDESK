using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;
using PCHomeAgent.Core.SmartHome;
using PCHomeAgent.Infrastructure.Configuration;

namespace PCHomeAgent.Infrastructure.Integration;

public sealed class SmartHomeCommandActionHandler : IActionHandler
{
    private static readonly HashSet<string> UnsafeDomains = new(StringComparer.OrdinalIgnoreCase)
    {
        "lock",
        "alarm_control_panel",
        "cover",
        "garage_door",
        "button"
    };

    private readonly IAgentSettingsAccessor _settingsAccessor;
    private readonly IReadOnlyDictionary<SmartHomeBridgeType, ISmartHomeProvider> _providers;
    private readonly IAgentLogger _logger;

    public SmartHomeCommandActionHandler(
        IAgentSettingsAccessor settingsAccessor,
        IEnumerable<ISmartHomeProvider> providers,
        IAgentLogger logger)
    {
        _settingsAccessor = settingsAccessor;
        _providers = providers.ToDictionary(provider => provider.BridgeType);
        _logger = logger;
    }

    public ActionType ActionType => ActionType.SmartHomeCommand;

    public async Task<ActionExecutionResult> ExecuteAsync(ActionConfig action, CancellationToken cancellationToken = default)
    {
        if (action.SmartHome is null)
        {
            return new ActionExecutionResult(ActionType, false, "smartHomeCommand requires a smartHome block.");
        }

        var settings = await _settingsAccessor.LoadAsync(cancellationToken);
        var smartHomeAction = action.SmartHome;

        if (RequiresConfirmation(smartHomeAction, settings))
        {
            var blocked = "Smart home action was blocked because it requires confirmation.";
            _logger.LogWarning(blocked);
            return new ActionExecutionResult(ActionType, false, blocked);
        }

        foreach (var bridgeType in ResolveProviderPriority(smartHomeAction, settings))
        {
            if (!_providers.TryGetValue(bridgeType, out var provider))
            {
                continue;
            }

            if (!provider.CanHandle(smartHomeAction, settings))
            {
                continue;
            }

            var providerResult = await provider.ExecuteAsync(smartHomeAction, settings, cancellationToken);
            if (providerResult.Succeeded || !providerResult.ShouldTryNextProvider)
            {
                return new ActionExecutionResult(ActionType, providerResult.Succeeded, providerResult.Message);
            }
        }

        return new ActionExecutionResult(
            ActionType,
            false,
            "No smart home provider could handle the configured action.");
    }

    private static IEnumerable<SmartHomeBridgeType> ResolveProviderPriority(
        SmartHomeCommandAction action,
        AgentSettings settings)
    {
        var ordered = new List<SmartHomeBridgeType>();

        if (action.Provider is not null)
        {
            ordered.Add(action.Provider.Value);
        }

        if (!ordered.Contains(SmartHomeBridgeType.HomeAssistant) &&
            (!string.IsNullOrWhiteSpace(action.Domain) ||
             !string.IsNullOrWhiteSpace(action.Service) ||
             !string.IsNullOrWhiteSpace(action.WebhookUrl)))
        {
            ordered.Add(SmartHomeBridgeType.HomeAssistant);
        }

        if (!ordered.Contains(SmartHomeBridgeType.Mqtt) &&
            !string.IsNullOrWhiteSpace(action.Topic))
        {
            ordered.Add(SmartHomeBridgeType.Mqtt);
        }

        if (!ordered.Contains(settings.SmartHomeBridge.PreferredBridge) &&
            settings.SmartHomeBridge.PreferredBridge is SmartHomeBridgeType.HomeAssistant or SmartHomeBridgeType.Mqtt)
        {
            ordered.Add(settings.SmartHomeBridge.PreferredBridge);
        }

        if (!ordered.Contains(SmartHomeBridgeType.HomeAssistant))
        {
            ordered.Add(SmartHomeBridgeType.HomeAssistant);
        }

        if (!ordered.Contains(SmartHomeBridgeType.Mqtt))
        {
            ordered.Add(SmartHomeBridgeType.Mqtt);
        }

        return ordered;
    }

    private static bool RequiresConfirmation(SmartHomeCommandAction action, AgentSettings settings)
    {
        if (action.RequiresConfirmation)
        {
            return true;
        }

        if (action.AllowUnsafeOperation || settings.SmartHomeBridge.AllowUnsafeOperationsWithoutConfirmation)
        {
            return false;
        }

        return !string.IsNullOrWhiteSpace(action.Domain) && UnsafeDomains.Contains(action.Domain);
    }
}
