namespace PCHomeAgent.Tests.TestFramework;

public static class Assert
{
    public static void True(bool condition, string? message = null)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message ?? "Expected condition to be true.");
        }
    }

    public static void False(bool condition, string? message = null)
    {
        if (condition)
        {
            throw new InvalidOperationException(message ?? "Expected condition to be false.");
        }
    }

    public static void Null(object? value, string? message = null)
    {
        if (value is not null)
        {
            throw new InvalidOperationException(message ?? $"Expected null but got '{value}'.");
        }
    }

    public static T NotNull<T>(T? value, string? message = null)
        where T : class
    {
        if (value is null)
        {
            throw new InvalidOperationException(message ?? "Expected value to be non-null.");
        }

        return value;
    }

    public static void Equal<T>(T expected, T actual, string? message = null)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException(message ?? $"Expected '{expected}' but got '{actual}'.");
        }
    }

    public static T Single<T>(IEnumerable<T> values, string? message = null)
    {
        var list = values.ToList();
        if (list.Count != 1)
        {
            throw new InvalidOperationException(message ?? $"Expected a single item but found {list.Count}.");
        }

        return list[0];
    }

    public static void All<T>(IEnumerable<T> values, Action<T> assertion)
    {
        foreach (var value in values)
        {
            assertion(value);
        }
    }

    public static void Contains<T>(IEnumerable<T> values, Func<T, bool> predicate, string? message = null)
    {
        if (!values.Any(predicate))
        {
            throw new InvalidOperationException(message ?? "Expected collection to contain a matching element.");
        }
    }
}
