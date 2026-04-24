namespace PCHomeAgent.Core.Audio;

public sealed class ClapDetectedEventArgs : EventArgs
{
    public ClapDetectedEventArgs(
        double peakAmplitude,
        double effectiveThreshold,
        int currentSequenceCount,
        DateTimeOffset detectedAt)
    {
        PeakAmplitude = peakAmplitude;
        EffectiveThreshold = effectiveThreshold;
        CurrentSequenceCount = currentSequenceCount;
        DetectedAt = detectedAt;
    }

    public double PeakAmplitude { get; }

    public double EffectiveThreshold { get; }

    public int CurrentSequenceCount { get; }

    public DateTimeOffset DetectedAt { get; }
}
