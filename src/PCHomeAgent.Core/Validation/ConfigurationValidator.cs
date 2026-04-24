using PCHomeAgent.Core.Configuration;
using System.Globalization;

namespace PCHomeAgent.Core.Validation;

public sealed class ConfigurationValidator
{
    private readonly HashSet<ActionType> _supportedActionTypes;

    public ConfigurationValidator(IEnumerable<ActionType> supportedActionTypes)
    {
        _supportedActionTypes = supportedActionTypes.ToHashSet();
    }

    public ConfigurationValidationResult Validate(AgentSettings settings)
    {
        var result = new ConfigurationValidationResult();

        ValidateCommands(settings, result);
        ValidateStartupApps(settings, result);
        ValidateVoice(settings, result);
        ValidateClaps(settings, result);
        ValidateHomeAssistant(settings, result);
        ValidateMqtt(settings, result);

        return result;
    }

    private void ValidateCommands(AgentSettings settings, ConfigurationValidationResult result)
    {
        var commandNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var command in settings.Commands)
        {
            if (string.IsNullOrWhiteSpace(command.Name))
            {
                result.Add("Commands must have a name.");
                continue;
            }

            if (!commandNames.Add(command.Name))
            {
                result.Add($"Command '{command.Name}' is duplicated.");
            }

            if (command.Actions.Count == 0)
            {
                result.Add($"Command '{command.Name}' must define at least one action.");
            }

            if (command.Triggers.Claps is < 1 or > 3)
            {
                result.Add($"Command '{command.Name}' uses an invalid clap count. Use 1, 2 or 3.");
            }

            foreach (var action in command.Actions)
            {
                ValidateAction(settings, command.Name, action, result);
            }
        }
    }

    private void ValidateAction(AgentSettings settings, string commandName, ActionConfig action, ConfigurationValidationResult result)
    {
        if (!_supportedActionTypes.Contains(action.Type))
        {
            result.Add($"Command '{commandName}' uses unsupported action type '{action.Type}'.");
        }

        switch (action.Type)
        {
            case ActionType.OpenApp:
                if (string.IsNullOrWhiteSpace(action.Path))
                {
                    result.Add($"Command '{commandName}' contains an openApp action without a path.");
                }

                break;

            case ActionType.OpenUrl:
            case ActionType.HomeAssistantWebhook:
                if (!Uri.TryCreate(action.Url, UriKind.Absolute, out _))
                {
                    result.Add($"Command '{commandName}' contains an invalid URL for '{action.Type}'.");
                }

                break;

            case ActionType.OpenYouTubeMusic:
                if (string.IsNullOrWhiteSpace(action.SearchText) && !Uri.TryCreate(action.Url, UriKind.Absolute, out _))
                {
                    result.Add($"Command '{commandName}' needs either 'searchText' or a valid 'url' for openYouTubeMusic.");
                }

                break;

            case ActionType.SmartHomeCommand:
                ValidateSmartHomeAction(commandName, action, result);
                break;

            case ActionType.PowerShell:
            case ActionType.BatchFile:
                if (!settings.Security.AllowDangerousCommands)
                {
                    result.Add($"Command '{commandName}' uses '{action.Type}', but dangerous commands are disabled.");
                }

                break;
        }
    }

    private static void ValidateSmartHomeAction(string commandName, ActionConfig action, ConfigurationValidationResult result)
    {
        if (action.SmartHome is null)
        {
            result.Add($"Command '{commandName}' uses smartHomeCommand without a smartHome block.");
            return;
        }

        var smartHome = action.SmartHome;
        var hasServiceCall = !string.IsNullOrWhiteSpace(smartHome.Domain) && !string.IsNullOrWhiteSpace(smartHome.Service);
        var hasWebhook = !string.IsNullOrWhiteSpace(smartHome.WebhookUrl);
        var hasMqtt = !string.IsNullOrWhiteSpace(smartHome.Topic);

        if (!hasServiceCall && !hasWebhook && !hasMqtt)
        {
            result.Add($"Command '{commandName}' smartHomeCommand must define a Home Assistant service call, webhookUrl or MQTT topic.");
        }

        if (!string.IsNullOrWhiteSpace(smartHome.WebhookUrl) &&
            !Uri.TryCreate(smartHome.WebhookUrl, UriKind.Absolute, out _))
        {
            result.Add($"Command '{commandName}' contains an invalid smartHome webhookUrl.");
        }

        if (smartHome.Provider == SmartHomeBridgeType.Mqtt && string.IsNullOrWhiteSpace(smartHome.Topic))
        {
            result.Add($"Command '{commandName}' uses MQTT smartHomeCommand without a topic.");
        }

        if (hasServiceCall && smartHome.Provider == SmartHomeBridgeType.Mqtt)
        {
            result.Add($"Command '{commandName}' mixes Home Assistant service fields with MQTT as the selected smart home provider.");
        }
    }

    private void ValidateStartupApps(AgentSettings settings, ConfigurationValidationResult result)
    {
        foreach (var startupApp in settings.StartupApps)
        {
            if (string.IsNullOrWhiteSpace(startupApp.Name))
            {
                result.Add("Startup apps must have a name.");
            }

            if (!_supportedActionTypes.Contains(startupApp.Type))
            {
                result.Add($"Startup app '{startupApp.Name}' uses unsupported startup action '{startupApp.Type}'.");
            }

            switch (startupApp.Type)
            {
                case ActionType.OpenApp:
                    if (string.IsNullOrWhiteSpace(startupApp.Path))
                    {
                        result.Add($"Startup app '{startupApp.Name}' must define a path.");
                    }

                    break;

                case ActionType.OpenUrl:
                    if (!Uri.TryCreate(startupApp.Url, UriKind.Absolute, out _))
                    {
                        result.Add($"Startup app '{startupApp.Name}' must define a valid URL.");
                    }

                    break;

                case ActionType.OpenYouTubeMusic:
                    if (string.IsNullOrWhiteSpace(startupApp.SearchText) &&
                        !Uri.TryCreate(startupApp.Url, UriKind.Absolute, out _))
                    {
                        result.Add($"Startup app '{startupApp.Name}' must define a YouTube Music URL or search text.");
                    }

                    break;

                default:
                    break;
            }

            if (startupApp.DelaySeconds < 0)
            {
                result.Add($"Startup app '{startupApp.Name}' cannot have a negative delay.");
            }
        }
    }

    private static void ValidateVoice(AgentSettings settings, ConfigurationValidationResult result)
    {
        if (settings.Voice.ResponseVolume is < 0 or > 100)
        {
            result.Add("Voice response volume must be between 0 and 100.");
        }

        if (settings.Voice.MinimumConfidence is < 0 or > 1)
        {
            result.Add("Voice minimumConfidence must be between 0 and 1.");
        }

        if (settings.Voice.Enabled &&
            settings.Voice.RequireWakePhrase &&
            settings.Voice.WakePhrases.All(phrase => string.IsNullOrWhiteSpace(phrase)))
        {
            result.Add("Voice wakePhrases must define at least one value when requireWakePhrase is enabled.");
        }

        var isKnownCulture = CultureInfo
            .GetCultures(CultureTypes.AllCultures)
            .Any(culture => string.Equals(
                culture.Name,
                settings.Voice.RecognitionCulture,
                StringComparison.OrdinalIgnoreCase));

        if (!isKnownCulture)
        {
            result.Add($"Voice recognitionCulture '{settings.Voice.RecognitionCulture}' is invalid.");
        }
    }

    private static void ValidateClaps(AgentSettings settings, ConfigurationValidationResult result)
    {
        if (settings.ClapDetection.SensitivityThreshold is < 0 or > 1)
        {
            result.Add("Clap sensitivityThreshold must be between 0 and 1.");
        }

        if (settings.ClapDetection.DebounceMilliseconds < 0)
        {
            result.Add("Clap debounceMilliseconds cannot be negative.");
        }

        if (settings.ClapDetection.SequenceTimeoutMilliseconds <= 0)
        {
            result.Add("Clap sequenceTimeoutMilliseconds must be greater than zero.");
        }

        if (settings.ClapDetection.CalibrationEnabled && settings.ClapDetection.CalibrationDurationSeconds <= 0)
        {
            result.Add("Clap calibrationDurationSeconds must be greater than zero when calibration is enabled.");
        }

        if (settings.ClapDetection.CalibrationMultiplier <= 0)
        {
            result.Add("Clap calibrationMultiplier must be greater than zero.");
        }
    }

    private static void ValidateHomeAssistant(AgentSettings settings, ConfigurationValidationResult result)
    {
        if (settings.HomeAssistant.Enabled && !Uri.TryCreate(settings.HomeAssistant.BaseUrl, UriKind.Absolute, out _))
        {
            result.Add("Home Assistant baseUrl must be a valid absolute URL when enabled.");
        }

        if (settings.HomeAssistant.ApiTimeoutSeconds <= 0)
        {
            result.Add("Home Assistant apiTimeoutSeconds must be greater than zero.");
        }
    }

    private static void ValidateMqtt(AgentSettings settings, ConfigurationValidationResult result)
    {
        if (!settings.Mqtt.Enabled)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(settings.Mqtt.Host))
        {
            result.Add("MQTT host must be configured when enabled.");
        }

        if (settings.Mqtt.Port is <= 0 or > 65535)
        {
            result.Add("MQTT port must be between 1 and 65535 when enabled.");
        }

        if (settings.Mqtt.KeepAliveSeconds <= 0)
        {
            result.Add("MQTT keepAliveSeconds must be greater than zero when enabled.");
        }
    }
}
