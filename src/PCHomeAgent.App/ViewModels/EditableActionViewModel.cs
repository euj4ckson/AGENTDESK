using PCHomeAgent.Core.Configuration;

namespace PCHomeAgent.App.ViewModels;

public sealed class EditableActionViewModel : ViewModelBase
{
    private ActionType _actionType = ActionType.OpenApp;
    private string _path = string.Empty;
    private string _arguments = string.Empty;
    private string _url = string.Empty;
    private string _searchText = string.Empty;
    private string _message = string.Empty;
    private string _contentType = "application/json";
    private int _delayAfterMs;
    private SmartHomeBridgeType _smartHomeProvider = SmartHomeBridgeType.HomeAssistant;
    private string _smartHomeDomain = string.Empty;
    private string _smartHomeService = string.Empty;
    private string _smartHomeEntityId = string.Empty;
    private string _smartHomeDataText = string.Empty;
    private string _smartHomeWebhookUrl = string.Empty;
    private string _smartHomePayload = string.Empty;
    private string _smartHomeTopic = string.Empty;
    private bool _smartHomeRequiresConfirmation;
    private bool _smartHomeAllowUnsafeOperation;

    public ActionType ActionType
    {
        get => _actionType;
        set
        {
            if (SetProperty(ref _actionType, value))
            {
                OnDescriptorChanged();
                RaiseSectionProperties();
            }
        }
    }

    public string Path
    {
        get => _path;
        set
        {
            if (SetProperty(ref _path, value))
            {
                OnDescriptorChanged();
            }
        }
    }

    public string Arguments
    {
        get => _arguments;
        set => SetProperty(ref _arguments, value);
    }

    public string Url
    {
        get => _url;
        set
        {
            if (SetProperty(ref _url, value))
            {
                OnDescriptorChanged();
            }
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                OnDescriptorChanged();
            }
        }
    }

    public string Message
    {
        get => _message;
        set => SetProperty(ref _message, value);
    }

    public string ContentType
    {
        get => _contentType;
        set => SetProperty(ref _contentType, value);
    }

    public int DelayAfterMs
    {
        get => _delayAfterMs;
        set => SetProperty(ref _delayAfterMs, value);
    }

    public SmartHomeBridgeType SmartHomeProvider
    {
        get => _smartHomeProvider;
        set
        {
            if (SetProperty(ref _smartHomeProvider, value))
            {
                OnDescriptorChanged();
            }
        }
    }

    public string SmartHomeDomain
    {
        get => _smartHomeDomain;
        set
        {
            if (SetProperty(ref _smartHomeDomain, value))
            {
                OnDescriptorChanged();
            }
        }
    }

    public string SmartHomeService
    {
        get => _smartHomeService;
        set
        {
            if (SetProperty(ref _smartHomeService, value))
            {
                OnDescriptorChanged();
            }
        }
    }

    public string SmartHomeEntityId
    {
        get => _smartHomeEntityId;
        set
        {
            if (SetProperty(ref _smartHomeEntityId, value))
            {
                OnDescriptorChanged();
            }
        }
    }

    public string SmartHomeDataText
    {
        get => _smartHomeDataText;
        set => SetProperty(ref _smartHomeDataText, value);
    }

    public string SmartHomeWebhookUrl
    {
        get => _smartHomeWebhookUrl;
        set
        {
            if (SetProperty(ref _smartHomeWebhookUrl, value))
            {
                OnDescriptorChanged();
            }
        }
    }

    public string SmartHomePayload
    {
        get => _smartHomePayload;
        set => SetProperty(ref _smartHomePayload, value);
    }

    public string SmartHomeTopic
    {
        get => _smartHomeTopic;
        set
        {
            if (SetProperty(ref _smartHomeTopic, value))
            {
                OnDescriptorChanged();
            }
        }
    }

    public bool SmartHomeRequiresConfirmation
    {
        get => _smartHomeRequiresConfirmation;
        set => SetProperty(ref _smartHomeRequiresConfirmation, value);
    }

    public bool SmartHomeAllowUnsafeOperation
    {
        get => _smartHomeAllowUnsafeOperation;
        set => SetProperty(ref _smartHomeAllowUnsafeOperation, value);
    }

    public bool IsOpenAppAction => ActionType == ActionType.OpenApp;

    public bool IsOpenUrlAction => ActionType == ActionType.OpenUrl;

    public bool IsYouTubeMusicAction => ActionType == ActionType.OpenYouTubeMusic;

    public bool IsSmartHomeAction => ActionType == ActionType.SmartHomeCommand;

    public bool IsHomeAssistantWebhookAction => ActionType == ActionType.HomeAssistantWebhook;

    public string DisplayName => ActionType switch
    {
        ActionType.OpenApp => $"Abrir app: {Shorten(Path)}",
        ActionType.OpenUrl => $"Abrir URL: {Shorten(Url)}",
        ActionType.OpenYouTubeMusic => $"YouTube Music: {Shorten(string.IsNullOrWhiteSpace(SearchText) ? Url : SearchText)}",
        ActionType.SmartHomeCommand => $"Smart Home: {Shorten(GetSmartHomeLabel())}",
        ActionType.HomeAssistantWebhook => $"Webhook HA: {Shorten(Url)}",
        _ => ActionType.ToString()
    };

    public ActionConfig ToModel()
    {
        return new ActionConfig
        {
            Type = ActionType,
            Path = NullIfWhiteSpace(Path),
            Arguments = NullIfWhiteSpace(Arguments),
            Url = NullIfWhiteSpace(Url),
            SearchText = NullIfWhiteSpace(SearchText),
            Message = NullIfWhiteSpace(Message),
            ContentType = string.IsNullOrWhiteSpace(ContentType) ? "application/json" : ContentType.Trim(),
            DelayAfterMs = DelayAfterMs,
            SmartHome = ActionType == ActionType.SmartHomeCommand
                ? new SmartHomeCommandAction
                {
                    Provider = SmartHomeProvider,
                    Domain = NullIfWhiteSpace(SmartHomeDomain),
                    Service = NullIfWhiteSpace(SmartHomeService),
                    EntityId = NullIfWhiteSpace(SmartHomeEntityId),
                    Data = ParseKeyValueBlock(SmartHomeDataText),
                    WebhookUrl = NullIfWhiteSpace(SmartHomeWebhookUrl),
                    Payload = NullIfWhiteSpace(SmartHomePayload),
                    ContentType = string.IsNullOrWhiteSpace(ContentType) ? "application/json" : ContentType.Trim(),
                    Topic = NullIfWhiteSpace(SmartHomeTopic),
                    RequiresConfirmation = SmartHomeRequiresConfirmation,
                    AllowUnsafeOperation = SmartHomeAllowUnsafeOperation
                }
                : null
        };
    }

    public static EditableActionViewModel CreateDefault()
    {
        return new EditableActionViewModel
        {
            ActionType = ActionType.OpenApp
        };
    }

    public static EditableActionViewModel FromModel(ActionConfig model)
    {
        return new EditableActionViewModel
        {
            ActionType = model.Type,
            Path = model.Path ?? string.Empty,
            Arguments = model.Arguments ?? string.Empty,
            Url = model.Url ?? string.Empty,
            SearchText = model.SearchText ?? string.Empty,
            Message = model.Message ?? string.Empty,
            ContentType = string.IsNullOrWhiteSpace(model.ContentType) ? "application/json" : model.ContentType,
            DelayAfterMs = model.DelayAfterMs,
            SmartHomeProvider = model.SmartHome?.Provider ?? SmartHomeBridgeType.HomeAssistant,
            SmartHomeDomain = model.SmartHome?.Domain ?? string.Empty,
            SmartHomeService = model.SmartHome?.Service ?? string.Empty,
            SmartHomeEntityId = model.SmartHome?.EntityId ?? string.Empty,
            SmartHomeDataText = SerializeKeyValueBlock(model.SmartHome?.Data),
            SmartHomeWebhookUrl = model.SmartHome?.WebhookUrl ?? string.Empty,
            SmartHomePayload = model.SmartHome?.Payload ?? string.Empty,
            SmartHomeTopic = model.SmartHome?.Topic ?? string.Empty,
            SmartHomeRequiresConfirmation = model.SmartHome?.RequiresConfirmation ?? false,
            SmartHomeAllowUnsafeOperation = model.SmartHome?.AllowUnsafeOperation ?? false
        };
    }

    private void RaiseSectionProperties()
    {
        OnPropertyChanged(nameof(IsOpenAppAction));
        OnPropertyChanged(nameof(IsOpenUrlAction));
        OnPropertyChanged(nameof(IsYouTubeMusicAction));
        OnPropertyChanged(nameof(IsSmartHomeAction));
        OnPropertyChanged(nameof(IsHomeAssistantWebhookAction));
    }

    private void OnDescriptorChanged()
    {
        OnPropertyChanged(nameof(DisplayName));
    }

    private string GetSmartHomeLabel()
    {
        if (!string.IsNullOrWhiteSpace(SmartHomeDomain) && !string.IsNullOrWhiteSpace(SmartHomeService))
        {
            return $"{SmartHomeDomain}.{SmartHomeService} {SmartHomeEntityId}".Trim();
        }

        if (!string.IsNullOrWhiteSpace(SmartHomeWebhookUrl))
        {
            return SmartHomeWebhookUrl;
        }

        if (!string.IsNullOrWhiteSpace(SmartHomeTopic))
        {
            return SmartHomeTopic;
        }

        return "novo comando";
    }

    private static Dictionary<string, string> ParseKeyValueBlock(string block)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rawLine in SplitLines(block))
        {
            var separatorIndex = rawLine.IndexOf('=');
            if (separatorIndex <= 0)
            {
                continue;
            }

            var key = rawLine[..separatorIndex].Trim();
            var value = rawLine[(separatorIndex + 1)..].Trim();
            if (!string.IsNullOrWhiteSpace(key))
            {
                result[key] = value;
            }
        }

        return result;
    }

    private static string SerializeKeyValueBlock(IReadOnlyDictionary<string, string>? values)
    {
        if (values is null || values.Count == 0)
        {
            return string.Empty;
        }

        return string.Join(
            Environment.NewLine,
            values.Select(pair => $"{pair.Key}={pair.Value}"));
    }

    private static IEnumerable<string> SplitLines(string value)
    {
        return value
            .Replace("\r", string.Empty)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static string Shorten(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "novo item";
        }

        var trimmed = value.Trim();
        return trimmed.Length > 36 ? $"{trimmed[..33]}..." : trimmed;
    }

    private static string? NullIfWhiteSpace(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
