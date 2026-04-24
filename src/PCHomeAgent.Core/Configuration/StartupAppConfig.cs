namespace PCHomeAgent.Core.Configuration;

public sealed class StartupAppConfig
{
    public ActionType Type { get; set; } = ActionType.OpenApp;

    public string Name { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;

    public string? Arguments { get; set; }

    public string? Url { get; set; }

    public string? SearchText { get; set; }

    public bool Enabled { get; set; } = true;

    public int DelaySeconds { get; set; }
}
