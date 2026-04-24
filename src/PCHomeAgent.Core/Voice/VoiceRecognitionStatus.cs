namespace PCHomeAgent.Core.Voice;

public sealed class VoiceRecognitionStatus
{
    public bool IsEnabled { get; init; }

    public bool IsRunning { get; init; }

    public string Provider { get; init; } = "none";

    public string CultureName { get; init; } = "pt-BR";

    public string StatusMessage { get; init; } = "Desativado.";

    public string? LastRecognizedText { get; init; }

    public DateTimeOffset? LastRecognizedAt { get; init; }
}
