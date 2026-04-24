using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;
using PCHomeAgent.Core.SmartHome;
using PCHomeAgent.Infrastructure.Configuration;
using PCHomeAgent.Infrastructure.Integration;
using PCHomeAgent.Tests.TestDoubles;
using PCHomeAgent.Tests.TestFramework;

namespace PCHomeAgent.Tests;

public sealed class SmartHomeCommandActionHandlerTests
{
    [Fact]
    public async Task ExecuteAsync_FallsBackToMqttWhenHomeAssistantRequestsRetry()
    {
        var settingsAccessor = new FakeSettingsAccessor(
            new AgentSettings
            {
                HomeAssistant = new HomeAssistantSettings
                {
                    Enabled = true
                },
                Mqtt = new MqttSettings
                {
                    Enabled = true
                }
            });
        var homeAssistantProvider = new FakeSmartHomeProvider(
            SmartHomeBridgeType.HomeAssistant,
            new SmartHomeExecutionResult(
                SmartHomeBridgeType.HomeAssistant,
                false,
                "Home Assistant offline.",
                shouldTryNextProvider: true));
        var mqttProvider = new FakeSmartHomeProvider(
            SmartHomeBridgeType.Mqtt,
            new SmartHomeExecutionResult(
                SmartHomeBridgeType.Mqtt,
                true,
                "MQTT published."));
        var handler = new SmartHomeCommandActionHandler(
            settingsAccessor,
            [ homeAssistantProvider, mqttProvider ],
            new FakeLogger());
        var action = new ActionConfig
        {
            Type = ActionType.SmartHomeCommand,
            SmartHome = new SmartHomeCommandAction
            {
                Domain = "light",
                Service = "turn_on",
                Topic = "home/light/quarto/set",
                Payload = "ON"
            }
        };

        var result = await handler.ExecuteAsync(action);

        Assert.True(result.Succeeded);
        Assert.Equal("MQTT published.", result.Message);
        Assert.Equal(1, homeAssistantProvider.ExecuteCount);
        Assert.Equal(1, mqttProvider.ExecuteCount);
    }

    [Fact]
    public async Task ExecuteAsync_BlocksUnsafeDomainsWithoutConfirmation()
    {
        var handler = new SmartHomeCommandActionHandler(
            new FakeSettingsAccessor(new AgentSettings()),
            [ new FakeSmartHomeProvider(SmartHomeBridgeType.HomeAssistant, new SmartHomeExecutionResult(SmartHomeBridgeType.HomeAssistant, true, "ok")) ],
            new FakeLogger());
        var action = new ActionConfig
        {
            Type = ActionType.SmartHomeCommand,
            SmartHome = new SmartHomeCommandAction
            {
                Domain = "lock",
                Service = "unlock",
                EntityId = "lock.porta_entrada"
            }
        };

        var result = await handler.ExecuteAsync(action);

        Assert.False(result.Succeeded);
        Assert.Contains([ result.Message ], message => message.Contains("requires confirmation", StringComparison.OrdinalIgnoreCase));
    }

    private sealed class FakeSettingsAccessor : IAgentSettingsAccessor
    {
        private readonly AgentSettings _settings;

        public FakeSettingsAccessor(AgentSettings settings)
        {
            _settings = settings;
        }

        public Task<AgentSettings> LoadAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_settings);
        }
    }

    private sealed class FakeSmartHomeProvider : ISmartHomeProvider
    {
        private readonly SmartHomeExecutionResult _result;

        public FakeSmartHomeProvider(SmartHomeBridgeType bridgeType, SmartHomeExecutionResult result)
        {
            BridgeType = bridgeType;
            _result = result;
        }

        public int ExecuteCount { get; private set; }

        public SmartHomeBridgeType BridgeType { get; }

        public bool CanHandle(SmartHomeCommandAction action, AgentSettings settings)
        {
            return true;
        }

        public Task<SmartHomeExecutionResult> ExecuteAsync(
            SmartHomeCommandAction action,
            AgentSettings settings,
            CancellationToken cancellationToken = default)
        {
            ExecuteCount++;
            return Task.FromResult(_result);
        }
    }
}
