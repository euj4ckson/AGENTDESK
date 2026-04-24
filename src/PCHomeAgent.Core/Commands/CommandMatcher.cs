using System.Globalization;
using System.Text;
using PCHomeAgent.Core.Configuration;

namespace PCHomeAgent.Core.Commands;

public sealed class CommandMatcher
{
    public AgentCommand? MatchVoicePhrase(AgentSettings settings, string recognizedPhrase)
    {
        var normalized = Normalize(recognizedPhrase);
        var extraction = StripWakePhrase(settings.Voice.WakePhrases, normalized);

        if (settings.Voice.RequireWakePhrase &&
            settings.Voice.WakePhrases.Count > 0 &&
            !extraction.HadWakePhrase)
        {
            return null;
        }

        return settings.Commands.FirstOrDefault(command =>
            command.Enabled &&
            command.Triggers.Voice.Any(trigger => Normalize(trigger) == extraction.NormalizedPhrase));
    }

    public AgentCommand? MatchClaps(IEnumerable<AgentCommand> commands, int clapCount)
    {
        return commands.FirstOrDefault(command =>
            command.Enabled &&
            command.Triggers.Claps == clapCount);
    }

    public static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value
            .Trim()
            .Normalize(NormalizationForm.FormD);

        var builder = new StringBuilder(normalized.Length);

        foreach (var character in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return string.Join(' ', builder
            .ToString()
            .Normalize(NormalizationForm.FormC)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    private static WakePhraseExtractionResult StripWakePhrase(IEnumerable<string> wakePhrases, string normalizedPhrase)
    {
        foreach (var wakePhrase in wakePhrases.Select(Normalize).Where(value => !string.IsNullOrWhiteSpace(value)))
        {
            if (normalizedPhrase == wakePhrase)
            {
                return new WakePhraseExtractionResult(string.Empty, true);
            }

            foreach (var prefix in new[] { $"{wakePhrase} ", $"{wakePhrase}, ", $"{wakePhrase}: " })
            {
                if (normalizedPhrase.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return new WakePhraseExtractionResult(normalizedPhrase[prefix.Length..].Trim(), true);
                }
            }
        }

        return new WakePhraseExtractionResult(normalizedPhrase, false);
    }

    private readonly record struct WakePhraseExtractionResult(string NormalizedPhrase, bool HadWakePhrase);
}
