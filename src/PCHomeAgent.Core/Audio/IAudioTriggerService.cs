using PCHomeAgent.Core.Configuration;

namespace PCHomeAgent.Core.Audio;

public interface IAudioTriggerService : IAsyncDisposable
{
    event EventHandler<ClapDetectedEventArgs>? ClapDetected;

    event EventHandler<ClapSequenceDetectedEventArgs>? SequenceDetected;

    AudioTriggerStatus Status { get; }

    Task ApplyConfigurationAsync(ClapSettings settings, CancellationToken cancellationToken = default);

    Task StopAsync(CancellationToken cancellationToken = default);
}
