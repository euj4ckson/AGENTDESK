using System.Net;
using System.Net.Http;
using System.Text;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Infrastructure.Integration;
using PCHomeAgent.Tests.TestDoubles;
using PCHomeAgent.Tests.TestFramework;

namespace PCHomeAgent.Tests;

public sealed class HomeAssistantProviderTests
{
    [Fact]
    public async Task ExecuteAsync_ReturnsOfflineMessageWithoutLeakingToken()
    {
        var previousToken = Environment.GetEnvironmentVariable("HOME_ASSISTANT_TOKEN");
        Environment.SetEnvironmentVariable("HOME_ASSISTANT_TOKEN", "super-secret-token");

        try
        {
            var logger = new FakeLogger();
            var httpClient = new HttpClient(new ThrowingHttpMessageHandler(new HttpRequestException("offline")));
            var provider = new HomeAssistantProvider(httpClient, logger);
            var settings = new AgentSettings
            {
                HomeAssistant = new HomeAssistantSettings
                {
                    Enabled = true,
                    BaseUrl = "http://homeassistant.local:8123",
                    TokenEnvironmentVariable = "HOME_ASSISTANT_TOKEN",
                    ApiTimeoutSeconds = 5
                }
            };
            var action = new SmartHomeCommandAction
            {
                Domain = "light",
                Service = "turn_on",
                EntityId = "light.quarto"
            };

            var result = await provider.ExecuteAsync(action, settings);

            Assert.False(result.Succeeded);
            Assert.Contains([ result.Message ], message => message.Contains("offline or unreachable", StringComparison.OrdinalIgnoreCase));
            Assert.False(logger.Messages.Any(message => message.Contains("super-secret-token", StringComparison.Ordinal)));
        }
        finally
        {
            Environment.SetEnvironmentVariable("HOME_ASSISTANT_TOKEN", previousToken);
        }
    }

    [Fact]
    public async Task ExecuteAsync_UsesBearerTokenForRestCalls()
    {
        var previousToken = Environment.GetEnvironmentVariable("HOME_ASSISTANT_TOKEN");
        Environment.SetEnvironmentVariable("HOME_ASSISTANT_TOKEN", "token-123");

        try
        {
            CapturingHttpMessageHandler? handler = null;
            var httpClient = new HttpClient(handler = new CapturingHttpMessageHandler());
            var provider = new HomeAssistantProvider(httpClient, new FakeLogger());
            var settings = new AgentSettings
            {
                HomeAssistant = new HomeAssistantSettings
                {
                    Enabled = true,
                    BaseUrl = "http://homeassistant.local:8123",
                    TokenEnvironmentVariable = "HOME_ASSISTANT_TOKEN",
                    ApiTimeoutSeconds = 5
                }
            };
            var action = new SmartHomeCommandAction
            {
                Domain = "scene",
                Service = "turn_on",
                EntityId = "scene.noite"
            };

            var result = await provider.ExecuteAsync(action, settings);

            Assert.True(result.Succeeded);
            Assert.NotNull(handler!.LastRequest);
            Assert.Equal("Bearer", handler.LastRequest!.Headers.Authorization!.Scheme);
            Assert.Equal("token-123", handler.LastRequest.Headers.Authorization!.Parameter);
        }
        finally
        {
            Environment.SetEnvironmentVariable("HOME_ASSISTANT_TOKEN", previousToken);
        }
    }

    private sealed class ThrowingHttpMessageHandler : HttpMessageHandler
    {
        private readonly Exception _exception;

        public ThrowingHttpMessageHandler(Exception exception)
        {
            _exception = exception;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            throw _exception;
        }
    }

    private sealed class CapturingHttpMessageHandler : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{}", Encoding.UTF8, "application/json")
                });
        }
    }
}
