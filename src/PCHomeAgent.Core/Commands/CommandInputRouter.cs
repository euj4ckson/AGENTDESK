using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;
using PCHomeAgent.Core.Voice;

namespace PCHomeAgent.Core.Commands;

public sealed class CommandInputRouter
{
    private readonly CommandDispatcher _commandDispatcher;
    private readonly CommandMatcher _commandMatcher;
    private readonly IVoiceResponseService _voiceResponseService;
    private readonly IAgentLogger _logger;

    public CommandInputRouter(
        CommandDispatcher commandDispatcher,
        CommandMatcher commandMatcher,
        IVoiceResponseService voiceResponseService,
        IAgentLogger logger)
    {
        _commandDispatcher = commandDispatcher;
        _commandMatcher = commandMatcher;
        _voiceResponseService = voiceResponseService;
        _logger = logger;
    }

    public async Task<CommandExecutionResult> ExecuteManualAsync(AgentCommand command, CancellationToken cancellationToken = default)
    {
        var result = await _commandDispatcher.ExecuteAsync(command, CommandMatchMode.Manual, cancellationToken);
        await SpeakResponseIfNeededAsync(command, result, cancellationToken);
        return result;
    }

    public async Task<CommandExecutionResult?> TryDispatchVoiceAsync(
        AgentSettings settings,
        string recognizedPhrase,
        CancellationToken cancellationToken = default)
    {
        if (!settings.AgentEnabled || !settings.Voice.Enabled)
        {
            _logger.LogInfo("Voice input ignored because voice recognition is disabled.");
            return null;
        }

        _logger.LogInfo($"Voice phrase recognized: '{recognizedPhrase}'.");

        var matchedCommand = _commandMatcher.MatchVoicePhrase(settings, recognizedPhrase);
        if (matchedCommand is null)
        {
            _logger.LogInfo($"No command matched voice phrase '{recognizedPhrase}'.");
            return null;
        }

        var result = await _commandDispatcher.ExecuteAsync(matchedCommand, CommandMatchMode.Voice, cancellationToken);
        await SpeakResponseIfNeededAsync(matchedCommand, result, cancellationToken);
        return result;
    }

    public async Task<CommandExecutionResult?> TryDispatchClapAsync(
        AgentSettings settings,
        int clapCount,
        CancellationToken cancellationToken = default)
    {
        if (!settings.AgentEnabled || !settings.ClapDetection.Enabled)
        {
            _logger.LogInfo("Clap input ignored because clap detection is disabled.");
            return null;
        }

        _logger.LogInfo($"Clap sequence recognized: {clapCount}.");

        var matchedCommand = _commandMatcher.MatchClaps(settings.Commands, clapCount);
        if (matchedCommand is null)
        {
            _logger.LogInfo($"No command matched clap sequence '{clapCount}'.");
            return null;
        }

        var result = await _commandDispatcher.ExecuteAsync(matchedCommand, CommandMatchMode.Clap, cancellationToken);
        await SpeakResponseIfNeededAsync(matchedCommand, result, cancellationToken);
        return result;
    }

    public Task SpeakPreviewAsync(string text, CancellationToken cancellationToken = default)
    {
        return _voiceResponseService.SpeakAsync(text, cancellationToken);
    }

    private async Task SpeakResponseIfNeededAsync(
        AgentCommand command,
        CommandExecutionResult result,
        CancellationToken cancellationToken)
    {
        if (!result.Succeeded || string.IsNullOrWhiteSpace(command.ResponseText))
        {
            return;
        }

        await _voiceResponseService.SpeakAsync(command.ResponseText, cancellationToken);
    }
}
