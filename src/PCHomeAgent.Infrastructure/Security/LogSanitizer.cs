using System.Text.RegularExpressions;

namespace PCHomeAgent.Infrastructure.Security;

public static partial class LogSanitizer
{
    [GeneratedRegex(@"(?i)\b(bearer)\s+[^\s]+")]
    private static partial Regex BearerRegex();

    [GeneratedRegex(@"(?i)\b(token|apikey|authorization)\b(\s*[:=]\s*)([^\s;]+)")]
    private static partial Regex SecretRegex();

    public static string Sanitize(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return string.Empty;
        }

        var sanitized = BearerRegex().Replace(message, "$1 ***");
        sanitized = SecretRegex().Replace(sanitized, "$1$2***");
        return sanitized;
    }
}
