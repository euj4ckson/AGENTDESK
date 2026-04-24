using System.Text;
using PCHomeAgent.Core.Execution;
using PCHomeAgent.Infrastructure.Security;

namespace PCHomeAgent.Infrastructure.Logging;

public sealed class FileAgentLogger : IAgentLogger
{
    private readonly object _syncRoot = new();

    public FileAgentLogger(string logDirectory, string fileName)
    {
        Directory.CreateDirectory(logDirectory);
        LogFilePath = Path.Combine(logDirectory, fileName);
    }

    public string LogFilePath { get; }

    public void LogInfo(string message)
    {
        Write("INF", message);
    }

    public void LogWarning(string message)
    {
        Write("WRN", message);
    }

    public void LogError(string message, Exception? exception = null)
    {
        Write("ERR", exception is null ? message : $"{message}{Environment.NewLine}{exception}");
    }

    private void Write(string level, string message)
    {
        var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss} [{level}] {LogSanitizer.Sanitize(message)}{Environment.NewLine}";

        lock (_syncRoot)
        {
            File.AppendAllText(LogFilePath, line, Encoding.UTF8);
        }
    }
}
