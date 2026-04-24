using PCHomeAgent.Core.Configuration;

namespace PCHomeAgent.Infrastructure.Configuration;

public interface IAgentSettingsAccessor
{
    Task<AgentSettings> LoadAsync(CancellationToken cancellationToken = default);
}
