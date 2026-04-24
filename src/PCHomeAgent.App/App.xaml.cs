using System.IO;
using System.Net.Http;
using System.Windows;
using WpfApplication = System.Windows.Application;
using PCHomeAgent.App.Services;
using PCHomeAgent.Core.Audio;
using PCHomeAgent.App.ViewModels;
using PCHomeAgent.Core.Commands;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;
using PCHomeAgent.Core.SmartHome;
using PCHomeAgent.Core.Validation;
using PCHomeAgent.Core.Voice;
using PCHomeAgent.Infrastructure.Audio;
using PCHomeAgent.Infrastructure.Autostart;
using PCHomeAgent.Infrastructure.Configuration;
using PCHomeAgent.Infrastructure.Execution;
using PCHomeAgent.Infrastructure.Integration;
using PCHomeAgent.Infrastructure.Logging;
using PCHomeAgent.Infrastructure.Startup;
using PCHomeAgent.Infrastructure.System;
using PCHomeAgent.Infrastructure.Voice;

namespace PCHomeAgent.App;

public partial class App : WpfApplication
{
    private TrayIconService? _trayIconService;
    private MainWindow? _mainWindow;
    private MainWindowViewModel? _viewModel;
    private FileAgentLogger? _logger;
    private HttpClient? _httpClient;
    private AgentInputCoordinator? _inputCoordinator;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        try
        {
            var baseDirectory = AppContext.BaseDirectory;
            DotEnvLoader.Load(Path.Combine(baseDirectory, "config", ".env"));

            var settingsPath = Path.Combine(baseDirectory, "config", "agentsettings.json");
            var settingsStore = new JsonSettingsStore(settingsPath);

            AgentSettings settings;
            try
            {
                settings = await settingsStore.LoadAsync();
            }
            catch (Exception exception)
            {
                settings = AgentSettings.CreateDefault();
                _logger = new FileAgentLogger(
                    Path.Combine(baseDirectory, settings.Logging.Directory),
                    settings.Logging.FileName);
                _logger.LogError("Failed to load the configuration file. Falling back to defaults.", exception);
            }

            _logger ??= new FileAgentLogger(
                Path.Combine(baseDirectory, settings.Logging.Directory),
                settings.Logging.FileName);
            _logger.LogInfo("PC Home Agent starting.");

            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(Math.Max(
                    5,
                    Math.Max(settings.HomeAssistant.ApiTimeoutSeconds, settings.HomeAssistant.WebhookTimeoutSeconds)))
            };

            ISmartHomeProvider[] smartHomeProviders =
            [
                new HomeAssistantProvider(_httpClient, _logger),
                new MqttSmartHomeProvider(_logger)
            ];

            IActionHandler[] handlers =
            [
                new OpenAppActionHandler(_logger),
                new OpenUrlActionHandler(_logger),
                new YouTubeMusicActionHandler(_logger),
                new SmartHomeCommandActionHandler(settingsStore, smartHomeProviders, _logger),
                new HomeAssistantWebhookActionHandler(_httpClient, _logger)
            ];

            var actionExecutor = new ActionExecutor(handlers, _logger);
            var validator = new ConfigurationValidator(actionExecutor.SupportedActionTypes);
            var commandDispatcher = new CommandDispatcher(actionExecutor, _logger);
            var commandMatcher = new CommandMatcher();
            IVoiceResponseService voiceResponseService = new WindowsVoiceResponseService(_logger);
            var commandInputRouter = new CommandInputRouter(commandDispatcher, commandMatcher, voiceResponseService, _logger);
            var startupAppRunner = new StartupAppRunner(actionExecutor, _logger);
            var autostartService = new WindowsAutostartService(_logger);
            var logFileReader = new LogFileReader(_logger.LogFilePath);
            IVoiceRecognitionService voiceRecognitionService = new WindowsSpeechRecognitionService(_logger);
            IAudioTriggerService audioTriggerService = new NaudioClapTriggerService(_logger);

            _inputCoordinator = new AgentInputCoordinator(
                voiceRecognitionService,
                voiceResponseService,
                audioTriggerService,
                commandInputRouter,
                _logger);

            _viewModel = new MainWindowViewModel(
                settingsStore,
                validator,
                commandInputRouter,
                _inputCoordinator,
                startupAppRunner,
                autostartService,
                logFileReader,
                _logger);

            await _viewModel.InitializeAsync();

            _mainWindow = new MainWindow
            {
                DataContext = _viewModel
            };

            _trayIconService = new TrayIconService(
                ShowMainWindow,
                ExitApplication,
                () => _viewModel.RunStartupAppsAsync());
            _trayIconService.Initialize();

            if (!HasArgument(e.Args, "--background"))
            {
                ShowMainWindow();
            }
            else
            {
                _logger.LogInfo("Application started in background mode.");
            }

            if (HasArgument(e.Args, "--startup") && _viewModel.AgentEnabled)
            {
                _ = _viewModel.RunStartupAppsAsync();
            }
        }
        catch (Exception exception)
        {
            _logger?.LogError("PC Home Agent failed to start.", exception);
            System.Windows.MessageBox.Show(
                $"PC Home Agent could not start.{Environment.NewLine}{exception.Message}",
                "PC Home Agent",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _inputCoordinator?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        _trayIconService?.Dispose();
        _httpClient?.Dispose();
        base.OnExit(e);
    }

    private void ShowMainWindow()
    {
        _mainWindow?.ShowFromTray();
    }

    private void ExitApplication()
    {
        _mainWindow?.PrepareForExit();
        _trayIconService?.Dispose();
        _logger?.LogInfo("PC Home Agent shutting down.");
        Shutdown();
    }

    private static bool HasArgument(IEnumerable<string> args, string value)
    {
        return args.Any(argument => string.Equals(argument, value, StringComparison.OrdinalIgnoreCase));
    }
}
