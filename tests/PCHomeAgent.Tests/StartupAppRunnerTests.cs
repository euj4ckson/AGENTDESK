using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;
using PCHomeAgent.Infrastructure.Startup;
using PCHomeAgent.Tests.TestDoubles;
using PCHomeAgent.Tests.TestFramework;

namespace PCHomeAgent.Tests;

public sealed class StartupAppRunnerTests
{
    [Fact]
    public async Task RunAsync_UsesConfiguredStartupActionTypes()
    {
        var handledActions = new List<ActionConfig>();
        var executor = new ActionExecutor(
            [
                new FakeActionHandler(ActionType.OpenUrl, handledActions),
                new FakeActionHandler(ActionType.OpenYouTubeMusic, handledActions)
            ],
            new FakeLogger());
        var runner = new StartupAppRunner(executor, new FakeLogger());

        await runner.RunAsync(
            [
                new StartupAppConfig
                {
                    Name = "Docs",
                    Type = ActionType.OpenUrl,
                    Url = "https://example.com"
                },
                new StartupAppConfig
                {
                    Name = "Foco",
                    Type = ActionType.OpenYouTubeMusic,
                    SearchText = "playlist foco"
                }
            ]);

        Assert.Equal(2, handledActions.Count);
        Assert.Equal(ActionType.OpenUrl, handledActions[0].Type);
        Assert.Equal("https://example.com", handledActions[0].Url);
        Assert.Equal(ActionType.OpenYouTubeMusic, handledActions[1].Type);
        Assert.Equal("playlist foco", handledActions[1].SearchText);
    }

    private sealed class FakeActionHandler : IActionHandler
    {
        private readonly List<ActionConfig> _handledActions;

        public FakeActionHandler(ActionType actionType, List<ActionConfig> handledActions)
        {
            ActionType = actionType;
            _handledActions = handledActions;
        }

        public ActionType ActionType { get; }

        public Task<ActionExecutionResult> ExecuteAsync(ActionConfig action, CancellationToken cancellationToken = default)
        {
            _handledActions.Add(action);
            return Task.FromResult(new ActionExecutionResult(action.Type, true, "ok"));
        }
    }
}
