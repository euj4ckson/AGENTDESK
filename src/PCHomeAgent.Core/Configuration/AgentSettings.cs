namespace PCHomeAgent.Core.Configuration;

public sealed class AgentSettings
{
    public bool AgentEnabled { get; set; } = true;

    public bool StartWithWindows { get; set; }

    public AutostartMethod PreferredAutostartMethod { get; set; } = AutostartMethod.TaskScheduler;

    public List<StartupAppConfig> StartupApps { get; set; } = [];

    public List<AgentCommand> Commands { get; set; } = [];

    public VoiceSettings Voice { get; set; } = new();

    public ClapSettings ClapDetection { get; set; } = new();

    public HomeAssistantSettings HomeAssistant { get; set; } = new();

    public MqttSettings Mqtt { get; set; } = new();

    public SmartHomeBridgeSettings SmartHomeBridge { get; set; } = new();

    public LoggingSettings Logging { get; set; } = new();

    public SecuritySettings Security { get; set; } = new();

    public static AgentSettings CreateDefault() =>
        new()
        {
            Commands =
            [
                new AgentCommand
                {
                    Name = "modo trabalho",
                    Triggers = new TriggerConfig
                    {
                        Voice = ["modo trabalho", "iniciar trabalho"],
                        Claps = 2
                    },
                    ResponseText = "Modo trabalho ativado.",
                    Actions =
                    [
                        new ActionConfig
                        {
                            Type = ActionType.OpenUrl,
                            Url = "https://chat.openai.com"
                        },
                        new ActionConfig
                        {
                            Type = ActionType.OpenYouTubeMusic,
                            SearchText = "playlist foco"
                        }
                    ]
                },
                new AgentCommand
                {
                    Name = "modo descanso",
                    Triggers = new TriggerConfig
                    {
                        Voice = ["modo descanso", "hora de relaxar"],
                        Claps = 3
                    },
                    ResponseText = "Modo descanso ativado.",
                    Actions =
                    [
                        new ActionConfig
                        {
                            Type = ActionType.OpenYouTubeMusic,
                            SearchText = "lofi"
                        }
                    ]
                }
            ]
        };
}
