namespace PCHomeAgent.Infrastructure.Logging;

public sealed class LogFileReader
{
    private readonly string _logFilePath;

    public LogFileReader(string logFilePath)
    {
        _logFilePath = logFilePath;
    }

    public IReadOnlyList<string> ReadRecent(int maxLines = 150)
    {
        if (!File.Exists(_logFilePath))
        {
            return [];
        }

        return File.ReadLines(_logFilePath).TakeLast(maxLines).ToArray();
    }
}
