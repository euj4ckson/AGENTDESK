using PCHomeAgent.Core.Configuration;

namespace PCHomeAgent.Core.Audio;

public sealed class ClapSequenceDetector
{
    private readonly ClapSettings _settings;
    private DateTimeOffset? _lastClapDetectedAt;
    private int _currentSequenceCount;

    public ClapSequenceDetector(ClapSettings settings)
    {
        _settings = settings;
    }

    public ClapSampleResult ProcessSample(double amplitude, DateTimeOffset timestamp)
    {
        var finishedSequence = Flush(timestamp);

        if (amplitude < _settings.SensitivityThreshold)
        {
            return new ClapSampleResult(false, _currentSequenceCount, finishedSequence);
        }

        if (_lastClapDetectedAt is not null &&
            timestamp - _lastClapDetectedAt < TimeSpan.FromMilliseconds(_settings.DebounceMilliseconds))
        {
            return new ClapSampleResult(false, _currentSequenceCount, finishedSequence);
        }

        _currentSequenceCount++;
        _lastClapDetectedAt = timestamp;
        return new ClapSampleResult(true, _currentSequenceCount, finishedSequence);
    }

    public int? Flush(DateTimeOffset timestamp)
    {
        if (_currentSequenceCount == 0 || _lastClapDetectedAt is null)
        {
            return null;
        }

        if (timestamp - _lastClapDetectedAt < TimeSpan.FromMilliseconds(_settings.SequenceTimeoutMilliseconds))
        {
            return null;
        }

        var detectedSequence = _currentSequenceCount;
        Reset();
        return detectedSequence;
    }

    public void Reset()
    {
        _currentSequenceCount = 0;
        _lastClapDetectedAt = null;
    }
}

public readonly record struct ClapSampleResult(
    bool ClapDetected,
    int CurrentSequenceCount,
    int? CompletedSequenceCount);
