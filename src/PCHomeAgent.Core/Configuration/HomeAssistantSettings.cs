namespace PCHomeAgent.Core.Configuration;

public sealed class HomeAssistantSettings
{
    public bool Enabled { get; set; }

    public string BaseUrl { get; set; } = "http://homeassistant.local:8123";

    public string TokenEnvironmentVariable { get; set; } = "HOME_ASSISTANT_TOKEN";

    public int ApiTimeoutSeconds { get; set; } = 10;

    public int WebhookTimeoutSeconds { get; set; } = 10;
}
