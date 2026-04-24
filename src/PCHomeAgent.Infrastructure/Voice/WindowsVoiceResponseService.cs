using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;
using PCHomeAgent.Core.Voice;

#if WINDOWS
using System.Globalization;
using System.Speech.Synthesis;
#endif

namespace PCHomeAgent.Infrastructure.Voice;

public sealed class WindowsVoiceResponseService : IVoiceResponseService
{
    private readonly IAgentLogger _logger;
    private readonly SemaphoreSlim _speakGate = new(1, 1);
    private VoiceSettings _settings = new();

#if WINDOWS
    private readonly SpeechSynthesizer _synthesizer;
#endif

    public WindowsVoiceResponseService(IAgentLogger logger)
    {
        _logger = logger;

#if WINDOWS
        _synthesizer = new SpeechSynthesizer();
        _synthesizer.SetOutputToDefaultAudioDevice();
#endif
    }

    public Task ApplyConfigurationAsync(VoiceSettings settings, CancellationToken cancellationToken = default)
    {
        _settings = settings;

#if WINDOWS
        _synthesizer.Volume = Math.Clamp(settings.ResponseVolume, 0, 100);
        TrySelectVoice(settings.RecognitionCulture);
#endif

        return Task.CompletedTask;
    }

    public async Task SpeakAsync(string text, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        await _speakGate.WaitAsync(cancellationToken);

        try
        {
            if (!_settings.ResponsesEnabled)
            {
                _logger.LogInfo("Voice response skipped because spoken responses are disabled.");
                return;
            }

#if WINDOWS
            _synthesizer.Volume = Math.Clamp(_settings.ResponseVolume, 0, 100);
            await Task.Run(() => _synthesizer.Speak(text.Trim()), cancellationToken);
            _logger.LogInfo($"Spoke voice response '{SanitizeForLog(text)}'.");
#else
            _logger.LogWarning("Voice response is not available on this runtime.");
#endif
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError("Failed to speak a voice response.", exception);
        }
        finally
        {
            _speakGate.Release();
        }
    }

    public ValueTask DisposeAsync()
    {
#if WINDOWS
        _synthesizer.Dispose();
#endif
        _speakGate.Dispose();
        return ValueTask.CompletedTask;
    }

#if WINDOWS
    private void TrySelectVoice(string cultureName)
    {
        try
        {
            var installedVoices = _synthesizer
                .GetInstalledVoices()
                .Select(voice => voice.VoiceInfo)
                .ToArray();

            var selectedVoice = installedVoices.FirstOrDefault(voice =>
                string.Equals(
                    voice.Culture.Name,
                    cultureName,
                    StringComparison.OrdinalIgnoreCase));

            selectedVoice ??= installedVoices.FirstOrDefault(voice =>
                string.Equals(
                    voice.Culture.TwoLetterISOLanguageName,
                    GetLanguageCode(cultureName),
                    StringComparison.OrdinalIgnoreCase));

            if (selectedVoice is null)
            {
                _logger.LogWarning($"No installed TTS voice matched '{cultureName}'. The default Windows voice will be used.");
                return;
            }

            _synthesizer.SelectVoice(selectedVoice.Name);
        }
        catch (Exception exception)
        {
            _logger.LogError("Failed to select the Windows TTS voice.", exception);
        }
    }

    private static string GetLanguageCode(string cultureName)
    {
        try
        {
            return CultureInfo.GetCultureInfo(cultureName).TwoLetterISOLanguageName;
        }
        catch (CultureNotFoundException)
        {
            return "pt";
        }
    }
#endif

    private static string SanitizeForLog(string text)
    {
        var trimmed = text.Trim();
        return trimmed.Length > 80 ? $"{trimmed[..77]}..." : trimmed;
    }
}
