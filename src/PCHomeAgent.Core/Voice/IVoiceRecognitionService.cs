using PCHomeAgent.Core.Configuration;

namespace PCHomeAgent.Core.Voice;

public interface IVoiceRecognitionService : IAsyncDisposable
{
    event EventHandler<VoiceRecognitionEventArgs>? SpeechRecognized;

    VoiceRecognitionStatus Status { get; }

    Task ApplyConfigurationAsync(AgentSettings settings, CancellationToken cancellationToken = default);

    Task StopAsync(CancellationToken cancellationToken = default);
}
