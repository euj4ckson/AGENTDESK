using System.Text.Json;
using System.Text.Json.Serialization;
using PCHomeAgent.Core.Configuration;

namespace PCHomeAgent.Infrastructure.Configuration;

public sealed class JsonSettingsStore : IAgentSettingsAccessor
{
    private readonly JsonSerializerOptions _serializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true,
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
        }
    };

    public JsonSettingsStore(string settingsPath)
    {
        SettingsPath = settingsPath;
    }

    public string SettingsPath { get; }

    public async Task<AgentSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        EnsureSettingsDirectory();

        if (!File.Exists(SettingsPath))
        {
            var settings = AgentSettings.CreateDefault();
            await SaveAsync(settings, cancellationToken);
            return settings;
        }

        await using var stream = File.OpenRead(SettingsPath);
        var settingsFromDisk = await JsonSerializer.DeserializeAsync<AgentSettings>(stream, _serializerOptions, cancellationToken);
        return settingsFromDisk ?? AgentSettings.CreateDefault();
    }

    public async Task SaveAsync(AgentSettings settings, CancellationToken cancellationToken = default)
    {
        EnsureSettingsDirectory();

        var json = JsonSerializer.Serialize(settings, _serializerOptions);
        var temporaryPath = $"{SettingsPath}.tmp";
        await File.WriteAllTextAsync(temporaryPath, json, cancellationToken);
        File.Move(temporaryPath, SettingsPath, true);
    }

    private void EnsureSettingsDirectory()
    {
        var directory = Path.GetDirectoryName(SettingsPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
