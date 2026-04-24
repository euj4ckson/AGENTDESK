namespace PCHomeAgent.Core.Configuration;

public sealed class ClapSettings
{
    public bool Enabled { get; set; }

    public double SensitivityThreshold { get; set; } = 0.22;

    public int DebounceMilliseconds { get; set; } = 250;

    public int SequenceTimeoutMilliseconds { get; set; } = 900;

    public bool CalibrationEnabled { get; set; } = true;

    public int CalibrationDurationSeconds { get; set; } = 3;

    public double CalibrationMultiplier { get; set; } = 1.8;

    public bool TestModeEnabled { get; set; }
}
