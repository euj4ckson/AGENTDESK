using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;
using PCHomeAgent.Tests.TestDoubles;
using PCHomeAgent.Tests.TestFramework;

namespace PCHomeAgent.Tests;

public sealed class ActionExecutorTests
{
    [Fact]
    public async Task ExecuteAsync_UsesMatchingHandlersInSequence()
    {
        var handledTypes = new List<ActionType>();
        var executor = new ActionExecutor(
            [
                new FakeActionHandler(ActionType.OpenUrl, handledTypes),
                new FakeActionHandler(ActionType.OpenApp, handledTypes)
            ],
            new FakeLogger());

        var results = await executor.ExecuteAsync(
            [
                new ActionConfig { Type = ActionType.OpenUrl, Url = "https://example.com" },
                new ActionConfig { Type = ActionType.OpenApp, Path = "C:\\Windows\\System32\\notepad.exe" }
            ]);

        Assert.Equal(2, results.Count);
        Assert.True(
            handledTypes.SequenceEqual([ ActionType.OpenUrl, ActionType.OpenApp ]),
            "Expected handlers to run in the configured order.");
        Assert.All(results, result => Assert.True(result.Succeeded));
    }

    private sealed class FakeActionHandler : IActionHandler
    {
        private readonly List<ActionType> _handledTypes;

        public FakeActionHandler(ActionType actionType, List<ActionType> handledTypes)
        {
            ActionType = actionType;
            _handledTypes = handledTypes;
        }

        public ActionType ActionType { get; }

        public Task<ActionExecutionResult> ExecuteAsync(ActionConfig action, CancellationToken cancellationToken = default)
        {
            _handledTypes.Add(action.Type);
            return Task.FromResult(new ActionExecutionResult(action.Type, true, "ok"));
        }
    }
}
