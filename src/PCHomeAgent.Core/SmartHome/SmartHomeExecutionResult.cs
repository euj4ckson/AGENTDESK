using PCHomeAgent.Core.Configuration;

namespace PCHomeAgent.Core.SmartHome;

public sealed class SmartHomeExecutionResult
{
    public SmartHomeExecutionResult(
        SmartHomeBridgeType bridgeType,
        bool succeeded,
        string message,
        bool shouldTryNextProvider = false)
    {
        BridgeType = bridgeType;
        Succeeded = succeeded;
        Message = message;
        ShouldTryNextProvider = shouldTryNextProvider;
    }

    public SmartHomeBridgeType BridgeType { get; }

    public bool Succeeded { get; }

    public string Message { get; }

    public bool ShouldTryNextProvider { get; }
}
