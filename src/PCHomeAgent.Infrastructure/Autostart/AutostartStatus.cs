using PCHomeAgent.Core.Configuration;

namespace PCHomeAgent.Infrastructure.Autostart;

public sealed class AutostartStatus
{
    public bool Enabled { get; init; }

    public AutostartMethod? Method { get; init; }

    public string Description { get; init; } = string.Empty;
}
