using PCHomeAgent.Core.Commands;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Tests.TestFramework;

namespace PCHomeAgent.Tests;

public sealed class CommandMatcherTests
{
    [Fact]
    public void MatchVoicePhrase_IgnoresWakeWordCaseAndAccents()
    {
        var settings = new AgentSettings
        {
            Voice = new VoiceSettings
            {
                WakePhrases = [ "Assistente" ],
                RequireWakePhrase = true
            },
            Commands =
            [
                new AgentCommand
                {
                    Name = "modo descanso",
                    Triggers = new TriggerConfig
                    {
                        Voice = [ "modo descanso" ]
                    }
                }
            ]
        };

        var matcher = new CommandMatcher();
        var matchedCommand = matcher.MatchVoicePhrase(settings, "ASSISTENTE, modo descanso");

        Assert.NotNull(matchedCommand);
        Assert.Equal("modo descanso", matchedCommand!.Name);
    }

    [Fact]
    public void MatchVoicePhrase_ReturnsNullWhenWakePhraseIsRequiredAndMissing()
    {
        var settings = new AgentSettings
        {
            Voice = new VoiceSettings
            {
                WakePhrases = [ "assistente" ],
                RequireWakePhrase = true
            },
            Commands =
            [
                new AgentCommand
                {
                    Name = "abrir discord",
                    Triggers = new TriggerConfig
                    {
                        Voice = [ "abrir discord" ]
                    }
                }
            ]
        };

        var matcher = new CommandMatcher();
        var matchedCommand = matcher.MatchVoicePhrase(settings, "abrir discord");

        Assert.Null(matchedCommand);
    }
}
