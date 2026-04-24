using PCHomeAgent.Core.Configuration;

namespace PCHomeAgent.Core.Execution;

public sealed class ActionExecutionResult
{
    public ActionExecutionResult(ActionType actionType, bool succeeded, string message)
    {
        ActionType = actionType;
        Succeeded = succeeded;
        Message = message;
    }

    public ActionType ActionType { get; }

    public bool Succeeded { get; }

    public string Message { get; }
}
