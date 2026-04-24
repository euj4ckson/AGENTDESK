#if WINDOWS
using System.Globalization;
using System.Speech.Recognition;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;
using PCHomeAgent.Core.Voice;

namespace PCHomeAgent.Infrastructure.Voice;

public sealed class WindowsSpeechRecognitionService : IVoiceRecognitionService
{
    private readonly object _syncRoot = new();
    private readonly IAgentLogger _logger;
    private SpeechRecognitionEngine? _engine;
    private AgentSettings _settings = AgentSettings.CreateDefault();
    private VoiceRecognitionStatus _status = new()
    {
        Provider = VoiceProviderType.WindowsSpeech.ToString(),
        CultureName = "pt-BR",
        StatusMessage = "Reconhecimento de voz desativado."
    };

    public WindowsSpeechRecognitionService(IAgentLogger logger)
    {
        _logger = logger;
    }

    public event EventHandler<VoiceRecognitionEventArgs>? SpeechRecognized;

    public VoiceRecognitionStatus Status
    {
        get
        {
            lock (_syncRoot)
            {
                return _status;
            }
        }
    }

    public async Task ApplyConfigurationAsync(AgentSettings settings, CancellationToken cancellationToken = default)
    {
        _settings = settings;

        if (!settings.Voice.Enabled)
        {
            await StopAsync(cancellationToken);
            SetStatus(
                isEnabled: false,
                isRunning: false,
                settings.Voice.Provider,
                settings.Voice.RecognitionCulture,
                "Reconhecimento de voz desativado pela configuracao.");
            return;
        }

        await Task.Run(() => StartOrRestart(settings), cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            StopRecognition();
            SetStatus(
                isEnabled: _settings.Voice.Enabled,
                isRunning: false,
                _settings.Voice.Provider,
                _settings.Voice.RecognitionCulture,
                _settings.Voice.Enabled ? "Reconhecimento de voz parado." : "Reconhecimento de voz desativado.");
        }, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }

    private void StartOrRestart(AgentSettings settings)
    {
        StopRecognition();

        var cultureName = string.IsNullOrWhiteSpace(settings.Voice.RecognitionCulture)
            ? "pt-BR"
            : settings.Voice.RecognitionCulture;

        try
        {
            var phrases = BuildGrammarPhrases(settings);
            if (phrases.Count == 0)
            {
                SetStatus(
                    isEnabled: true,
                    isRunning: false,
                    settings.Voice.Provider,
                    cultureName,
                    "Nenhum gatilho de voz configurado.");
                return;
            }

            var culture = CultureInfo.GetCultureInfo(cultureName);
            var engine = new SpeechRecognitionEngine(culture);
            engine.LoadGrammar(BuildGrammar(culture, phrases));
            engine.SpeechRecognized += OnSpeechRecognized;
            engine.SpeechRecognitionRejected += OnSpeechRecognitionRejected;
            engine.AudioSignalProblemOccurred += OnAudioSignalProblemOccurred;
            engine.SetInputToDefaultAudioDevice();
            engine.RecognizeAsync(RecognizeMode.Multiple);

            lock (_syncRoot)
            {
                _engine = engine;
            }

            SetStatus(
                isEnabled: true,
                isRunning: true,
                settings.Voice.Provider,
                culture.Name,
                $"Reconhecimento de voz ativo em {culture.Name}.");
            _logger.LogInfo($"Voice recognition started with {phrases.Count} phrases and culture {culture.Name}.");
        }
        catch (Exception exception)
        {
            SetStatus(
                isEnabled: true,
                isRunning: false,
                settings.Voice.Provider,
                cultureName,
                "Falha ao iniciar o reconhecimento de voz.");
            _logger.LogError("Failed to start voice recognition.", exception);
        }
    }

    private void OnSpeechRecognized(object? sender, SpeechRecognizedEventArgs eventArgs)
    {
        if (eventArgs.Result.Confidence < _settings.Voice.MinimumConfidence)
        {
            return;
        }

        var recognizedAt = DateTimeOffset.Now;
        SetStatus(
            isEnabled: true,
            isRunning: true,
            _settings.Voice.Provider,
            _settings.Voice.RecognitionCulture,
            $"Ultimo reconhecimento: {eventArgs.Result.Text}.",
            lastRecognizedText: eventArgs.Result.Text,
            lastRecognizedAt: recognizedAt);

        SpeechRecognized?.Invoke(
            this,
            new VoiceRecognitionEventArgs(
                eventArgs.Result.Text,
                eventArgs.Result.Confidence,
                recognizedAt));
    }

    private void OnSpeechRecognitionRejected(object? sender, SpeechRecognitionRejectedEventArgs eventArgs)
    {
        if (string.IsNullOrWhiteSpace(eventArgs.Result?.Text))
        {
            return;
        }

        _logger.LogInfo(
            $"Voice phrase rejected: '{eventArgs.Result.Text}' with confidence {eventArgs.Result.Confidence:0.00}.");
    }

    private void OnAudioSignalProblemOccurred(object? sender, AudioSignalProblemOccurredEventArgs eventArgs)
    {
        SetStatus(
            isEnabled: true,
            isRunning: false,
            _settings.Voice.Provider,
            _settings.Voice.RecognitionCulture,
            $"Problema de audio: {eventArgs.AudioSignalProblem}.");
        _logger.LogWarning($"Voice recognition audio problem: {eventArgs.AudioSignalProblem}.");
    }

    private void StopRecognition()
    {
        SpeechRecognitionEngine? engine;

        lock (_syncRoot)
        {
            engine = _engine;
            _engine = null;
        }

        if (engine is null)
        {
            return;
        }

        try
        {
            engine.SpeechRecognized -= OnSpeechRecognized;
            engine.SpeechRecognitionRejected -= OnSpeechRecognitionRejected;
            engine.AudioSignalProblemOccurred -= OnAudioSignalProblemOccurred;
            engine.RecognizeAsyncCancel();
            engine.RecognizeAsyncStop();
        }
        catch (Exception exception)
        {
            _logger.LogWarning($"Voice recognition stop raised an exception: {exception.Message}");
        }
        finally
        {
            engine.Dispose();
        }
    }

    private void SetStatus(
        bool isEnabled,
        bool isRunning,
        VoiceProviderType provider,
        string cultureName,
        string message,
        string? lastRecognizedText = null,
        DateTimeOffset? lastRecognizedAt = null)
    {
        lock (_syncRoot)
        {
            var current = _status;
            _status = new VoiceRecognitionStatus
            {
                IsEnabled = isEnabled,
                IsRunning = isRunning,
                Provider = provider.ToString(),
                CultureName = cultureName,
                StatusMessage = message,
                LastRecognizedText = lastRecognizedText ?? current.LastRecognizedText,
                LastRecognizedAt = lastRecognizedAt ?? current.LastRecognizedAt
            };
        }
    }

    private static Grammar BuildGrammar(CultureInfo culture, IReadOnlyCollection<string> phrases)
    {
        var grammarBuilder = new GrammarBuilder
        {
            Culture = culture
        };
        grammarBuilder.Append(new Choices(phrases.ToArray()));
        return new Grammar(grammarBuilder)
        {
            Name = "pc-home-agent-command-phrases"
        };
    }

    private static IReadOnlyCollection<string> BuildGrammarPhrases(AgentSettings settings)
    {
        var phrases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var wakePhrases = settings.Voice.WakePhrases
            .Where(phrase => !string.IsNullOrWhiteSpace(phrase))
            .Select(phrase => phrase.Trim())
            .ToArray();

        foreach (var command in settings.Commands.Where(command => command.Enabled))
        {
            foreach (var trigger in command.Triggers.Voice.Where(phrase => !string.IsNullOrWhiteSpace(phrase)).Select(phrase => phrase.Trim()))
            {
                if (!settings.Voice.RequireWakePhrase)
                {
                    phrases.Add(trigger);
                }

                if (wakePhrases.Length == 0)
                {
                    phrases.Add(trigger);
                    continue;
                }

                foreach (var wakePhrase in wakePhrases)
                {
                    phrases.Add($"{wakePhrase} {trigger}");
                }
            }
        }

        return phrases;
    }
}
#endif
