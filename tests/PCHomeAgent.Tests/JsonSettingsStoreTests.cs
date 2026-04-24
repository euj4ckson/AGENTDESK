using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Infrastructure.Configuration;
using PCHomeAgent.Tests.TestFramework;

namespace PCHomeAgent.Tests;

public sealed class JsonSettingsStoreTests
{
    [Fact]
    public async Task LoadAsync_ParsesConfiguredCommand()
    {
        var directory = CreateTempDirectory();

        try
        {
            var settingsPath = Path.Combine(directory, "agentsettings.json");
            await File.WriteAllTextAsync(
                settingsPath,
                """
                {
                  "agentEnabled": true,
                  "commands": [
                    {
                      "name": "modo trabalho",
                      "triggers": {
                        "voice": [ "modo trabalho" ],
                        "claps": 2
                      },
                      "actions": [
                        {
                          "type": "openUrl",
                          "url": "https://example.com"
                        }
                      ]
                    }
                  ]
                }
                """);

            var store = new JsonSettingsStore(settingsPath);
            var settings = await store.LoadAsync();

            Assert.True(settings.AgentEnabled);
            Assert.Single(settings.Commands);
            Assert.Equal("modo trabalho", settings.Commands[0].Name);
            Assert.Equal(ActionType.OpenUrl, settings.Commands[0].Actions[0].Type);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task LoadAsync_ParsesSmartHomeCommand()
    {
        var directory = CreateTempDirectory();

        try
        {
            var settingsPath = Path.Combine(directory, "agentsettings.json");
            await File.WriteAllTextAsync(
                settingsPath,
                """
                {
                  "commands": [
                    {
                      "name": "ligar luz",
                      "actions": [
                        {
                          "type": "smartHomeCommand",
                          "smartHome": {
                            "provider": "homeAssistant",
                            "domain": "light",
                            "service": "turn_on",
                            "entityId": "light.quarto"
                          }
                        }
                      ]
                    }
                  ]
                }
                """);

            var store = new JsonSettingsStore(settingsPath);
            var settings = await store.LoadAsync();
            var smartHome = Assert.NotNull(settings.Commands[0].Actions[0].SmartHome);

            Assert.Equal(ActionType.SmartHomeCommand, settings.Commands[0].Actions[0].Type);
            Assert.Equal("light", smartHome.Domain);
            Assert.Equal("turn_on", smartHome.Service);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "PCHomeAgentTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
