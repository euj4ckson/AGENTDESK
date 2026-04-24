namespace PCHomeAgent.Core.Configuration;

public sealed class ActionConfig
{
    public ActionType Type { get; set; }

    public string? Path { get; set; }

    public string? Arguments { get; set; }

    public string? Url { get; set; }

    public string? SearchText { get; set; }

    public string? Message { get; set; }

    public string? ContentType { get; set; }

    public SmartHomeCommandAction? SmartHome { get; set; }

    public int DelayAfterMs { get; set; }
}
