namespace PCHomeAgent.Core.Configuration;

public sealed class MqttSettings
{
    public bool Enabled { get; set; }

    public string Host { get; set; } = "localhost";

    public int Port { get; set; } = 1883;

    public string ClientId { get; set; } = "pc-home-agent";

    public int KeepAliveSeconds { get; set; } = 30;

    public string? UsernameEnvironmentVariable { get; set; }

    public string? PasswordEnvironmentVariable { get; set; }
}
