using System.Diagnostics;
using System.Runtime.Versioning;
using Microsoft.Win32;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;

namespace PCHomeAgent.Infrastructure.Autostart;

[SupportedOSPlatform("windows")]
public sealed class WindowsAutostartService
{
    private const string TaskName = "PC Home Agent";
    private const string RegistryRunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RegistryValueName = "PC Home Agent";
    private readonly IAgentLogger _logger;

    public WindowsAutostartService(IAgentLogger logger)
    {
        _logger = logger;
    }

    public async Task<AutostartStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        if (await ScheduledTaskExistsAsync(cancellationToken))
        {
            return new AutostartStatus
            {
                Enabled = true,
                Method = AutostartMethod.TaskScheduler,
                Description = "Enabled via Task Scheduler."
            };
        }

        using var key = Registry.CurrentUser.OpenSubKey(RegistryRunKeyPath, false);
        var runValue = key?.GetValue(RegistryValueName) as string;
        if (!string.IsNullOrWhiteSpace(runValue))
        {
            return new AutostartStatus
            {
                Enabled = true,
                Method = AutostartMethod.RegistryRun,
                Description = "Enabled via HKCU Run."
            };
        }

        return new AutostartStatus
        {
            Enabled = false,
            Description = "Autostart is disabled."
        };
    }

    public async Task<AutostartStatus> EnableAsync(AutostartMethod preferredMethod, string launchArguments, CancellationToken cancellationToken = default)
    {
        await DisableAsync(cancellationToken);

        if (preferredMethod == AutostartMethod.TaskScheduler)
        {
            var taskStatus = await TryEnableTaskSchedulerAsync(launchArguments, cancellationToken);
            if (taskStatus.Enabled)
            {
                _logger.LogInfo("Autostart enabled via Task Scheduler.");
                return taskStatus;
            }

            _logger.LogWarning($"Task Scheduler registration failed. Falling back to HKCU Run. {taskStatus.Description}");
        }

        var registryStatus = EnableRegistryRun(launchArguments);
        _logger.LogInfo("Autostart enabled via HKCU Run.");
        return registryStatus;
    }

    public async Task DisableAsync(CancellationToken cancellationToken = default)
    {
        await TryDeleteScheduledTaskAsync(cancellationToken);
        DeleteRegistryRun();
    }

    private async Task<AutostartStatus> TryEnableTaskSchedulerAsync(string launchArguments, CancellationToken cancellationToken)
    {
        var launchCommand = BuildLaunchCommand(launchArguments);
        var result = await RunProcessAsync(
            "schtasks.exe",
            ["/Create", "/SC", "ONLOGON", "/TN", TaskName, "/TR", launchCommand, "/RL", "LIMITED", "/F"],
            cancellationToken);

        if (result.ExitCode == 0)
        {
            return new AutostartStatus
            {
                Enabled = true,
                Method = AutostartMethod.TaskScheduler,
                Description = "Enabled via Task Scheduler."
            };
        }

        return new AutostartStatus
        {
            Enabled = false,
            Description = string.IsNullOrWhiteSpace(result.Error)
                ? result.Output
                : result.Error
        };
    }

    private async Task<bool> ScheduledTaskExistsAsync(CancellationToken cancellationToken)
    {
        var result = await RunProcessAsync(
            "schtasks.exe",
            ["/Query", "/TN", TaskName],
            cancellationToken);

        return result.ExitCode == 0;
    }

    private async Task TryDeleteScheduledTaskAsync(CancellationToken cancellationToken)
    {
        var result = await RunProcessAsync(
            "schtasks.exe",
            ["/Delete", "/TN", TaskName, "/F"],
            cancellationToken);

        if (result.ExitCode == 0)
        {
            _logger.LogInfo("Removed Task Scheduler autostart entry.");
        }
    }

    private static AutostartStatus EnableRegistryRun(string launchArguments)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RegistryRunKeyPath);
        key.SetValue(RegistryValueName, BuildLaunchCommand(launchArguments));

        return new AutostartStatus
        {
            Enabled = true,
            Method = AutostartMethod.RegistryRun,
            Description = "Enabled via HKCU Run."
        };
    }

    private static void DeleteRegistryRun()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RegistryRunKeyPath, writable: true);
        key?.DeleteValue(RegistryValueName, false);
    }

    private static string BuildLaunchCommand(string launchArguments)
    {
        var executablePath =
            Environment.ProcessPath ??
            Process.GetCurrentProcess().MainModule?.FileName ??
            throw new InvalidOperationException("Unable to determine the current executable path.");

        return string.IsNullOrWhiteSpace(launchArguments)
            ? $"\"{executablePath}\""
            : $"\"{executablePath}\" {launchArguments}";
    }

    private static async Task<ProcessResult> RunProcessAsync(string fileName, IEnumerable<string> arguments, CancellationToken cancellationToken)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };

        foreach (var argument in arguments)
        {
            process.StartInfo.ArgumentList.Add(argument);
        }

        process.Start();

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync(cancellationToken);

        return new ProcessResult(process.ExitCode, await outputTask, await errorTask);
    }

    private sealed record ProcessResult(int ExitCode, string Output, string Error);
}
