namespace PCHomeAgent.Core.Configuration;

public sealed class SmartHomeCommandAction
{
    public SmartHomeBridgeType? Provider { get; set; }

    public string? Domain { get; set; }

    public string? Service { get; set; }

    public string? EntityId { get; set; }

    public Dictionary<string, string> Data { get; set; } = [];

    public string? WebhookUrl { get; set; }

    public string? Payload { get; set; }

    public string ContentType { get; set; } = "application/json";

    public string? Topic { get; set; }

    public bool RequiresConfirmation { get; set; }

    public bool AllowUnsafeOperation { get; set; }
}
