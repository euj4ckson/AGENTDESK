using MQTTnet;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;
using PCHomeAgent.Core.SmartHome;

namespace PCHomeAgent.Infrastructure.Integration;

public sealed class MqttSmartHomeProvider : ISmartHomeProvider
{
    private readonly IAgentLogger _logger;

    public MqttSmartHomeProvider(IAgentLogger logger)
    {
        _logger = logger;
    }

    public SmartHomeBridgeType BridgeType => SmartHomeBridgeType.Mqtt;

    public bool CanHandle(SmartHomeCommandAction action, AgentSettings settings)
    {
        return !string.IsNullOrWhiteSpace(action.Topic);
    }

    public async Task<SmartHomeExecutionResult> ExecuteAsync(
        SmartHomeCommandAction action,
        AgentSettings settings,
        CancellationToken cancellationToken = default)
    {
        if (!settings.Mqtt.Enabled)
        {
            return new SmartHomeExecutionResult(
                BridgeType,
                false,
                "MQTT is disabled in the configuration.");
        }

        if (string.IsNullOrWhiteSpace(action.Topic))
        {
            return new SmartHomeExecutionResult(
                BridgeType,
                false,
                "MQTT smart home command requires a topic.");
        }

        try
        {
            var username = ReadEnvironmentVariable(settings.Mqtt.UsernameEnvironmentVariable);
            var password = ReadEnvironmentVariable(settings.Mqtt.PasswordEnvironmentVariable);

            var optionsBuilder = new MqttClientOptionsBuilder()
                .WithTcpServer(settings.Mqtt.Host, settings.Mqtt.Port)
                .WithClientId(string.IsNullOrWhiteSpace(settings.Mqtt.ClientId) ? "pc-home-agent" : settings.Mqtt.ClientId)
                .WithKeepAlivePeriod(TimeSpan.FromSeconds(Math.Max(1, settings.Mqtt.KeepAliveSeconds)));

            if (!string.IsNullOrWhiteSpace(username))
            {
                optionsBuilder = optionsBuilder.WithCredentials(username, password);
            }

            using var client = new MqttClientFactory().CreateMqttClient();
            await client.ConnectAsync(optionsBuilder.Build(), cancellationToken);

            var message = new MqttApplicationMessageBuilder()
                .WithTopic(action.Topic)
                .WithPayload(action.Payload ?? string.Empty)
                .Build();

            await client.PublishAsync(message, cancellationToken);
            await client.DisconnectAsync(cancellationToken: cancellationToken);

            var success = $"MQTT published to topic '{action.Topic}'.";
            _logger.LogInfo(success);
            return new SmartHomeExecutionResult(BridgeType, true, success);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            var failure = $"MQTT broker at '{settings.Mqtt.Host}:{settings.Mqtt.Port}' timed out.";
            _logger.LogWarning(failure);
            return new SmartHomeExecutionResult(BridgeType, false, failure);
        }
        catch (Exception exception)
        {
            var failure = $"MQTT broker at '{settings.Mqtt.Host}:{settings.Mqtt.Port}' is unavailable: {exception.Message}";
            _logger.LogWarning(failure);
            return new SmartHomeExecutionResult(BridgeType, false, failure);
        }
    }

    private static string? ReadEnvironmentVariable(string? variableName)
    {
        return string.IsNullOrWhiteSpace(variableName)
            ? null
            : Environment.GetEnvironmentVariable(variableName);
    }
}
