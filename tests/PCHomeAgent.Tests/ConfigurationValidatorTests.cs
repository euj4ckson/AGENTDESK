using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Validation;
using PCHomeAgent.Tests.TestFramework;

namespace PCHomeAgent.Tests;

public sealed class ConfigurationValidatorTests
{
    [Fact]
    public void Validate_FlagsUnsupportedAndDangerousActions()
    {
        var settings = new AgentSettings
        {
            Commands =
            [
                new AgentCommand
                {
                    Name = "desligar tudo",
                    Actions =
                    [
                        new ActionConfig
                        {
                            Type = ActionType.PowerShell,
                            Path = "Stop-Computer"
                        }
                    ]
                }
            ]
        };

        var validator = new ConfigurationValidator([ ActionType.OpenUrl ]);
        var result = validator.Validate(settings);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("unsupported action type", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Errors, error => error.Contains("dangerous commands are disabled", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_FlagsInvalidVoiceAndClapConfiguration()
    {
        var settings = new AgentSettings
        {
            Voice = new VoiceSettings
            {
                Enabled = true,
                RecognitionCulture = "invalid-culture-value-123",
                RequireWakePhrase = true,
                WakePhrases = [ " " ],
                MinimumConfidence = 1.5
            },
            ClapDetection = new ClapSettings
            {
                Enabled = true,
                CalibrationEnabled = true,
                CalibrationDurationSeconds = 0,
                CalibrationMultiplier = 0
            }
        };

        var validator = new ConfigurationValidator([ ActionType.OpenUrl ]);
        var result = validator.Validate(settings);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("minimumConfidence", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Errors, error => error.Contains("wakePhrases", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Errors, error => error.Contains("recognitionCulture", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Errors, error => error.Contains("calibrationDurationSeconds", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Errors, error => error.Contains("calibrationMultiplier", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_FlagsInvalidSmartHomeCommandConfiguration()
    {
        var settings = new AgentSettings
        {
            Commands =
            [
                new AgentCommand
                {
                    Name = "acender luz",
                    Actions =
                    [
                        new ActionConfig
                        {
                            Type = ActionType.SmartHomeCommand,
                            SmartHome = new SmartHomeCommandAction
                            {
                                Provider = SmartHomeBridgeType.Mqtt,
                                Domain = "light",
                                Service = "turn_on"
                            }
                        }
                    ]
                }
            ]
        };

        var validator = new ConfigurationValidator([ ActionType.SmartHomeCommand ]);
        var result = validator.Validate(settings);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("without a topic", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Errors, error => error.Contains("mixes Home Assistant service fields with MQTT", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_AcceptsStartupUrlAndYouTubeMusicItems()
    {
        var settings = new AgentSettings
        {
            StartupApps =
            [
                new StartupAppConfig
                {
                    Name = "Docs",
                    Type = ActionType.OpenUrl,
                    Url = "https://example.com"
                },
                new StartupAppConfig
                {
                    Name = "Foco",
                    Type = ActionType.OpenYouTubeMusic,
                    SearchText = "playlist foco"
                }
            ]
        };

        var validator = new ConfigurationValidator([ ActionType.OpenUrl, ActionType.OpenYouTubeMusic ]);
        var result = validator.Validate(settings);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_FlagsInvalidStartupUrlConfiguration()
    {
        var settings = new AgentSettings
        {
            StartupApps =
            [
                new StartupAppConfig
                {
                    Name = "Busca quebrada",
                    Type = ActionType.OpenUrl,
                    Url = "nao-e-url"
                }
            ]
        };

        var validator = new ConfigurationValidator([ ActionType.OpenUrl ]);
        var result = validator.Validate(settings);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("valid URL", StringComparison.OrdinalIgnoreCase));
    }
}
