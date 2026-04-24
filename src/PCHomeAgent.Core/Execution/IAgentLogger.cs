namespace PCHomeAgent.Core.Execution;

public interface IAgentLogger
{
    void LogInfo(string message);

    void LogWarning(string message);

    void LogError(string message, Exception? exception = null);
}
