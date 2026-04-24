using PCHomeAgent.Core.Audio;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Tests.TestFramework;

namespace PCHomeAgent.Tests;

public sealed class ClapSequenceDetectorTests
{
    [Fact]
    public void ProcessSample_DetectsDoubleClapAfterTimeout()
    {
        var detector = new ClapSequenceDetector(
            new ClapSettings
            {
                Enabled = true,
                SensitivityThreshold = 0.5,
                DebounceMilliseconds = 100,
                SequenceTimeoutMilliseconds = 400
            });

        var start = DateTimeOffset.UtcNow;

        var firstClap = detector.ProcessSample(0.9, start);
        var secondClap = detector.ProcessSample(0.8, start.AddMilliseconds(160));
        var sequence = detector.ProcessSample(0.1, start.AddMilliseconds(620));

        Assert.True(firstClap.ClapDetected);
        Assert.Equal(1, firstClap.CurrentSequenceCount);
        Assert.True(secondClap.ClapDetected);
        Assert.Equal(2, secondClap.CurrentSequenceCount);
        Assert.Equal(2, sequence.CompletedSequenceCount);
    }
}
