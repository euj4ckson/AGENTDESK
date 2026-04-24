namespace PCHomeAgent.Core.Configuration;

public sealed class LoggingSettings
{
    public string Directory { get; set; } = "logs";

    public string FileName { get; set; } = "agent.log";
}
