using PCHomeAgent.Core.Commands;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;
using PCHomeAgent.Tests.TestDoubles;
using PCHomeAgent.Tests.TestFramework;

namespace PCHomeAgent.Tests;

public sealed class CommandInputRouterTests
{
    [Fact]
    public async Task TryDispatchVoiceAsync_UsesTheSharedDispatcherPath()
    {
        var logger = new FakeLogger();
        var voiceResponseService = new FakeVoiceResponseService();
        var router = CreateRouter(logger, voiceResponseService);
        var settings = new AgentSettings
        {
            AgentEnabled = true,
            Voice = new VoiceSettings
            {
                Enabled = true,
                WakePhrases = [ "assistente" ],
                RequireWakePhrase = true
            },
            Commands =
            [
                new AgentCommand
                {
                    Name = "modo trabalho",
                    ResponseText = "Modo trabalho ativado.",
                    Triggers = new TriggerConfig
                    {
                        Voice = [ "modo trabalho" ]
                    },
                    Actions =
                    [
                        new ActionConfig
                        {
                            Type = ActionType.OpenUrl,
                            Url = "https://example.com/trabalho"
                        }
                    ]
                }
            ]
        };

        var result = await router.TryDispatchVoiceAsync(settings, "assistente modo trabalho");

        Assert.NotNull(result);
        Assert.Equal("modo trabalho", result!.CommandName);
        Assert.Equal(CommandMatchMode.Voice, result.MatchMode);
        Assert.Contains(voiceResponseService.SpokenTexts, text => text == "Modo trabalho ativado.");
        Assert.Contains(logger.Messages, message => message.Contains("Executing command 'modo trabalho' via Voice.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TryDispatchClapAsync_UsesTheSharedDispatcherPath()
    {
        var logger = new FakeLogger();
        var voiceResponseService = new FakeVoiceResponseService();
        var router = CreateRouter(logger, voiceResponseService);
        var settings = new AgentSettings
        {
            AgentEnabled = true,
            ClapDetection = new ClapSettings
            {
                Enabled = true
            },
            Commands =
            [
                new AgentCommand
                {
                    Name = "modo descanso",
                    ResponseText = "Modo descanso ativado.",
                    Triggers = new TriggerConfig
                    {
                        Claps = 3
                    },
                    Actions =
                    [
                        new ActionConfig
                        {
                            Type = ActionType.OpenUrl,
                            Url = "https://example.com/descanso"
                        }
                    ]
                }
            ]
        };

        var result = await router.TryDispatchClapAsync(settings, 3);

        Assert.NotNull(result);
        Assert.Equal("modo descanso", result!.CommandName);
        Assert.Equal(CommandMatchMode.Clap, result.MatchMode);
        Assert.Contains(voiceResponseService.SpokenTexts, text => text == "Modo descanso ativado.");
        Assert.Contains(logger.Messages, message => message.Contains("Executing command 'modo descanso' via Clap.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteManualAsync_AlsoSpeaksConfiguredResponse()
    {
        var logger = new FakeLogger();
        var voiceResponseService = new FakeVoiceResponseService();
        var router = CreateRouter(logger, voiceResponseService);
        var command = new AgentCommand
        {
            Name = "teste manual",
            ResponseText = "Teste manual confirmado.",
            Actions =
            [
                new ActionConfig
                {
                    Type = ActionType.OpenUrl,
                    Url = "https://example.com"
                }
            ]
        };

        var result = await router.ExecuteManualAsync(command);

        Assert.True(result.Succeeded);
        Assert.Contains(voiceResponseService.SpokenTexts, text => text == "Teste manual confirmado.");
    }

    private static CommandInputRouter CreateRouter(FakeLogger logger, FakeVoiceResponseService voiceResponseService)
    {
        var executor = new ActionExecutor(
            [
                new FakeActionHandler()
            ],
            logger);
        var dispatcher = new CommandDispatcher(executor, logger);
        return new CommandInputRouter(dispatcher, new CommandMatcher(), voiceResponseService, logger);
    }

    private sealed class FakeActionHandler : IActionHandler
    {
        public ActionType ActionType => ActionType.OpenUrl;

        public Task<ActionExecutionResult> ExecuteAsync(ActionConfig action, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new ActionExecutionResult(action.Type, true, "ok"));
        }
    }
}
