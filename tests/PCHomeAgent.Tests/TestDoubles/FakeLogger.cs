using PCHomeAgent.Core.Execution;

namespace PCHomeAgent.Tests.TestDoubles;

public sealed class FakeLogger : IAgentLogger
{
    public List<string> Messages { get; } = [];

    public void LogInfo(string message)
    {
        Messages.Add(message);
    }

    public void LogWarning(string message)
    {
        Messages.Add(message);
    }

    public void LogError(string message, Exception? exception = null)
    {
        Messages.Add(exception is null ? message : $"{message} {exception.Message}");
    }
}
