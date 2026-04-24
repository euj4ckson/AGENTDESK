namespace PCHomeAgent.Core.Configuration;

public sealed class SmartHomeBridgeSettings
{
    public SmartHomeBridgeType PreferredBridge { get; set; } = SmartHomeBridgeType.HomeAssistant;

    public bool AllowUnsafeOperationsWithoutConfirmation { get; set; }
}
