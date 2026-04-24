using PCHomeAgent.Core.Configuration;

namespace PCHomeAgent.Core.Voice;

public interface IVoiceResponseService : IAsyncDisposable
{
    Task ApplyConfigurationAsync(VoiceSettings settings, CancellationToken cancellationToken = default);

    Task SpeakAsync(string text, CancellationToken cancellationToken = default);
}
