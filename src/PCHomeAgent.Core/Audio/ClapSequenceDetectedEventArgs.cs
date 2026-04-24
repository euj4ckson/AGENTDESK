namespace PCHomeAgent.Core.Audio;

public sealed class ClapSequenceDetectedEventArgs : EventArgs
{
    public ClapSequenceDetectedEventArgs(int clapCount, DateTimeOffset detectedAt)
    {
        ClapCount = clapCount;
        DetectedAt = detectedAt;
    }

    public int ClapCount { get; }

    public DateTimeOffset DetectedAt { get; }
}
