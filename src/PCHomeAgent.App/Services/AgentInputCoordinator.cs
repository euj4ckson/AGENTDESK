using PCHomeAgent.Core.Audio;
using PCHomeAgent.Core.Commands;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;
using PCHomeAgent.Core.Voice;

namespace PCHomeAgent.App.Services;

public sealed class AgentInputCoordinator : IAsyncDisposable
{
    private readonly IVoiceRecognitionService _voiceRecognitionService;
    private readonly IVoiceResponseService _voiceResponseService;
    private readonly IAudioTriggerService _audioTriggerService;
    private readonly CommandInputRouter _commandInputRouter;
    private readonly IAgentLogger _logger;
    private readonly SemaphoreSlim _settingsGate = new(1, 1);
    private AgentSettings _settings = AgentSettings.CreateDefault();

    public AgentInputCoordinator(
        IVoiceRecognitionService voiceRecognitionService,
        IVoiceResponseService voiceResponseService,
        IAudioTriggerService audioTriggerService,
        CommandInputRouter commandInputRouter,
        IAgentLogger logger)
    {
        _voiceRecognitionService = voiceRecognitionService;
        _voiceResponseService = voiceResponseService;
        _audioTriggerService = audioTriggerService;
        _commandInputRouter = commandInputRouter;
        _logger = logger;

        _voiceRecognitionService.SpeechRecognized += OnSpeechRecognized;
        _audioTriggerService.ClapDetected += OnClapDetected;
        _audioTriggerService.SequenceDetected += OnClapSequenceDetected;
    }

    public event EventHandler? StatusChanged;

    public AgentInputRuntimeSnapshot GetSnapshot()
    {
        return new AgentInputRuntimeSnapshot(_voiceRecognitionService.Status, _audioTriggerService.Status);
    }

    public async Task ApplySettingsAsync(AgentSettings settings, CancellationToken cancellationToken = default)
    {
        await _settingsGate.WaitAsync(cancellationToken);

        try
        {
            _settings = settings;
            await _voiceResponseService.ApplyConfigurationAsync(settings.Voice, cancellationToken);

            if (!settings.AgentEnabled)
            {
                await _voiceRecognitionService.StopAsync(cancellationToken);
                await _audioTriggerService.StopAsync(cancellationToken);
                _logger.LogInfo("Input monitoring paused because the agent is disabled.");
            }
            else
            {
                await _voiceRecognitionService.ApplyConfigurationAsync(settings, cancellationToken);
                await _audioTriggerService.ApplyConfigurationAsync(settings.ClapDetection, cancellationToken);
            }
        }
        finally
        {
            _settingsGate.Release();
        }

        RaiseStatusChanged();
    }

    public async ValueTask DisposeAsync()
    {
        _voiceRecognitionService.SpeechRecognized -= OnSpeechRecognized;
        _audioTriggerService.ClapDetected -= OnClapDetected;
        _audioTriggerService.SequenceDetected -= OnClapSequenceDetected;

        await _voiceRecognitionService.DisposeAsync();
        await _voiceResponseService.DisposeAsync();
        await _audioTriggerService.DisposeAsync();
        _settingsGate.Dispose();
    }

    public Task PreviewVoiceResponseAsync(string text, CancellationToken cancellationToken = default)
    {
        return _commandInputRouter.SpeakPreviewAsync(text, cancellationToken);
    }

    private void OnSpeechRecognized(object? sender, VoiceRecognitionEventArgs eventArgs)
    {
        _ = HandleSpeechRecognizedAsync(eventArgs);
    }

    private void OnClapDetected(object? sender, ClapDetectedEventArgs eventArgs)
    {
        RaiseStatusChanged();
    }

    private void OnClapSequenceDetected(object? sender, ClapSequenceDetectedEventArgs eventArgs)
    {
        _ = HandleClapSequenceAsync(eventArgs);
    }

    private async Task HandleSpeechRecognizedAsync(VoiceRecognitionEventArgs eventArgs)
    {
        try
        {
            await _commandInputRouter.TryDispatchVoiceAsync(_settings, eventArgs.Text);
        }
        catch (Exception exception)
        {
            _logger.LogError("Failed to route a recognized voice phrase.", exception);
        }
        finally
        {
            RaiseStatusChanged();
        }
    }

    private async Task HandleClapSequenceAsync(ClapSequenceDetectedEventArgs eventArgs)
    {
        try
        {
            await _commandInputRouter.TryDispatchClapAsync(_settings, eventArgs.ClapCount);
        }
        catch (Exception exception)
        {
            _logger.LogError("Failed to route a clap sequence.", exception);
        }
        finally
        {
            RaiseStatusChanged();
        }
    }

    private void RaiseStatusChanged()
    {
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }
}

public sealed class AgentInputRuntimeSnapshot
{
    public AgentInputRuntimeSnapshot(VoiceRecognitionStatus voice, AudioTriggerStatus audio)
    {
        Voice = voice;
        Audio = audio;
    }

    public VoiceRecognitionStatus Voice { get; }

    public AudioTriggerStatus Audio { get; }
}
