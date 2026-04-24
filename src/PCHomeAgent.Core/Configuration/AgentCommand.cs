namespace PCHomeAgent.Core.Configuration;

public sealed class AgentCommand
{
    public string Name { get; set; } = string.Empty;

    public bool Enabled { get; set; } = true;

    public TriggerConfig Triggers { get; set; } = new();

    public List<ActionConfig> Actions { get; set; } = [];

    public string? ResponseText { get; set; }
}
