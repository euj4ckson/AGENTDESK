using System.Reflection;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Infrastructure.Voice;
using PCHomeAgent.Tests.TestFramework;

namespace PCHomeAgent.Tests;

public static class Program
{
    public static int Main(string[] args)
    {
        if (TryRunVoiceDemo(args))
        {
            return 0;
        }

        var testMethods = Assembly
            .GetExecutingAssembly()
            .GetTypes()
            .Where(type => type is { IsAbstract: false, IsClass: true })
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .ToArray();

        var failures = new List<string>();

        foreach (var method in testMethods)
        {
            var instance = method.IsStatic ? null : Activator.CreateInstance(method.DeclaringType!);

            try
            {
                var result = method.Invoke(instance, null);
                if (result is Task task)
                {
                    task.GetAwaiter().GetResult();
                }

                Console.WriteLine($"PASS {method.DeclaringType!.Name}.{method.Name}");
            }
            catch (Exception exception)
            {
                var actual = exception is TargetInvocationException { InnerException: not null }
                    ? exception.InnerException
                    : exception;

                failures.Add($"{method.DeclaringType!.Name}.{method.Name}: {actual!.Message}");
                Console.Error.WriteLine($"FAIL {method.DeclaringType!.Name}.{method.Name}");
                Console.Error.WriteLine(actual);
            }
        }

        Console.WriteLine($"Ran {testMethods.Length} test(s).");

        if (failures.Count == 0)
        {
            return 0;
        }

        Console.Error.WriteLine($"{failures.Count} test(s) failed.");
        return 1;
    }

    private static bool TryRunVoiceDemo(IReadOnlyList<string> args)
    {
        if (!args.Any(argument => string.Equals(argument, "--voice-demo", StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        var phrase = args.SkipWhile(argument => !string.Equals(argument, "--voice-demo", StringComparison.OrdinalIgnoreCase))
            .Skip(1)
            .FirstOrDefault();

        phrase = string.IsNullOrWhiteSpace(phrase)
            ? "Teste de resposta falada do PC Home Agent pelo projeto de testes."
            : phrase;

        var logger = new TestDoubles.FakeLogger();
        var voiceResponseService = new WindowsVoiceResponseService(logger);
        voiceResponseService.ApplyConfigurationAsync(
            new VoiceSettings
            {
                ResponsesEnabled = true,
                ResponseVolume = 100,
                RecognitionCulture = "pt-BR"
            }).GetAwaiter().GetResult();
        voiceResponseService.SpeakAsync(phrase).GetAwaiter().GetResult();
        voiceResponseService.DisposeAsync().AsTask().GetAwaiter().GetResult();

        Console.WriteLine($"VOICE DEMO: {phrase}");
        return true;
    }
}
