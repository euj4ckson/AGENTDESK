namespace PCHomeAgent.Core.Configuration;

public sealed class SecuritySettings
{
    public bool AllowDangerousCommands { get; set; }

    public List<string> AllowedPowerShellCommands { get; set; } = [];

    public List<string> AllowedBatchFiles { get; set; } = [];
}
