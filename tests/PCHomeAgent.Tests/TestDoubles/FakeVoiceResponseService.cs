using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Voice;

namespace PCHomeAgent.Tests.TestDoubles;

public sealed class FakeVoiceResponseService : IVoiceResponseService
{
    public VoiceSettings LastConfiguration { get; private set; } = new();

    public List<string> SpokenTexts { get; } = [];

    public Task ApplyConfigurationAsync(VoiceSettings settings, CancellationToken cancellationToken = default)
    {
        LastConfiguration = settings;
        return Task.CompletedTask;
    }

    public Task SpeakAsync(string text, CancellationToken cancellationToken = default)
    {
        SpokenTexts.Add(text);
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        return ValueTask.CompletedTask;
    }
}
