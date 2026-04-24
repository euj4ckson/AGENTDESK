namespace PCHomeAgent.Core.Configuration;

public enum ActionType
{
    Unknown = 0,
    OpenApp,
    OpenUrl,
    OpenYouTubeMusic,
    SmartHomeCommand,
    HomeAssistantWebhook,
    PowerShell,
    BatchFile,
    Webhook,
    MqttPublish,
    HomeAssistantService,
    MediaPlayPause,
    MediaNext,
    MediaPrevious,
    SetVolume
}
