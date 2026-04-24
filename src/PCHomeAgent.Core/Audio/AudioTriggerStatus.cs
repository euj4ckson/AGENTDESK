namespace PCHomeAgent.Core.Audio;

public sealed class AudioTriggerStatus
{
    public bool IsEnabled { get; init; }

    public bool IsRunning { get; init; }

    public bool IsCalibrating { get; init; }

    public double EffectiveSensitivityThreshold { get; init; }

    public DateTimeOffset? LastClapDetectedAt { get; init; }

    public int? LastCompletedSequenceCount { get; init; }

    public string StatusMessage { get; init; } = "Desativado.";
}
