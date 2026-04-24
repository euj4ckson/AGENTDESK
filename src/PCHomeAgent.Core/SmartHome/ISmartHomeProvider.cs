using PCHomeAgent.Core.Configuration;

namespace PCHomeAgent.Core.SmartHome;

public interface ISmartHomeProvider
{
    SmartHomeBridgeType BridgeType { get; }

    bool CanHandle(SmartHomeCommandAction action, AgentSettings settings);

    Task<SmartHomeExecutionResult> ExecuteAsync(
        SmartHomeCommandAction action,
        AgentSettings settings,
        CancellationToken cancellationToken = default);
}
