namespace PCHomeAgent.Core.Validation;

public sealed class ConfigurationValidationResult
{
    public List<string> Errors { get; } = [];

    public bool IsValid => Errors.Count == 0;

    public void Add(string message)
    {
        Errors.Add(message);
    }
}
