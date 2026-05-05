using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using PCHomeAgent.App.Services;
using PCHomeAgent.Core.Commands;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Validation;
using PCHomeAgent.Infrastructure.Autostart;
using PCHomeAgent.Infrastructure.Configuration;
using PCHomeAgent.Infrastructure.Logging;
using PCHomeAgent.Infrastructure.Startup;

namespace PCHomeAgent.App.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly JsonSettingsStore _settingsStore;
    private readonly ConfigurationValidator _validator;
    private readonly CommandInputRouter _commandInputRouter;
    private readonly AgentInputCoordinator _inputCoordinator;
    private readonly StartupAppRunner _startupAppRunner;
    private readonly WindowsAutostartService _autostartService;
    private readonly LogFileReader _logFileReader;
    private readonly FileAgentLogger _logger;

    private AgentSettings _settings = AgentSettings.CreateDefault();
    private EditableStartupAppViewModel? _selectedStartupApp;
    private EditableCommandViewModel? _selectedCommand;
    private EditableActionViewModel? _selectedAction;
    private bool _agentEnabled = true;
    private bool _startWithWindows;
    private AutostartMethod _preferredAutostartMethod = AutostartMethod.TaskScheduler;
    private bool _voiceEnabled;
    private string _voiceRecognitionCulture = "pt-BR";
    private string _voiceWakePhrasesText = "assistente";
    private bool _voiceRequireWakePhrase = true;
    private double _voiceMinimumConfidence = 0.65;
    private bool _voiceResponsesEnabled = true;
    private int _voiceResponseVolume = 80;
    private bool _clapEnabled;
    private double _clapSensitivityThreshold = 0.22;
    private int _clapDebounceMilliseconds = 250;
    private int _clapSequenceTimeoutMilliseconds = 900;
    private bool _clapCalibrationEnabled = true;
    private int _clapCalibrationDurationSeconds = 3;
    private double _clapCalibrationMultiplier = 1.8;
    private bool _clapTestModeEnabled;
    private bool _homeAssistantEnabled;
    private string _homeAssistantBaseUrl = "http://homeassistant.local:8123";
    private string _homeAssistantTokenEnvironmentVariable = "HOME_ASSISTANT_TOKEN";
    private int _homeAssistantApiTimeoutSeconds = 10;
    private int _homeAssistantWebhookTimeoutSeconds = 10;
    private bool _mqttEnabled;
    private string _mqttHost = "localhost";
    private int _mqttPort = 1883;
    private string _mqttClientId = "pc-home-agent";
    private int _mqttKeepAliveSeconds = 30;
    private string _mqttUsernameEnvironmentVariable = "MQTT_USERNAME";
    private string _mqttPasswordEnvironmentVariable = "MQTT_PASSWORD";
    private SmartHomeBridgeType _preferredBridge = SmartHomeBridgeType.HomeAssistant;
    private bool _allowUnsafeOperationsWithoutConfirmation;
    private string _lastCommandResult = "Nenhum comando executado nesta sessao.";
    private string _microphoneStatus = "Desativado.";
    private string _voiceStatus = "Desativado.";
    private string _homeAssistantStatus = "Desativado.";
    private string _mqttStatus = "Desativado.";
    private string _autostartStatus = "Nao configurado.";

    public MainWindowViewModel(
        JsonSettingsStore settingsStore,
        ConfigurationValidator validator,
        CommandInputRouter commandInputRouter,
        AgentInputCoordinator inputCoordinator,
        StartupAppRunner startupAppRunner,
        WindowsAutostartService autostartService,
        LogFileReader logFileReader,
        FileAgentLogger logger)
    {
        _settingsStore = settingsStore;
        _validator = validator;
        _commandInputRouter = commandInputRouter;
        _inputCoordinator = inputCoordinator;
        _startupAppRunner = startupAppRunner;
        _autostartService = autostartService;
        _logFileReader = logFileReader;
        _logger = logger;
        _inputCoordinator.StatusChanged += OnInputCoordinatorStatusChanged;

        ReloadCommand = new AsyncCommand(ReloadAsync);
        ApplySettingsCommand = new AsyncCommand(ApplySettingsAsync);
        TestSelectedCommandCommand = new AsyncCommand(RunSelectedCommandAsync, () => SelectedCommand is not null);
        PreviewVoiceResponseCommand = new AsyncCommand(PreviewVoiceResponseAsync);
        RunStartupAppsCommand = new AsyncCommand(RunStartupAppsAsync);
        AddStartupAppCommand = new RelayCommand(AddStartupApp);
        AddBlankStartupAppCommand = new RelayCommand(AddBlankStartupApp);
        AddStartupUrlCommand = new RelayCommand(AddStartupUrl);
        AddStartupGoogleSearchCommand = new RelayCommand(AddStartupGoogleSearch);
        AddStartupYouTubeMusicCommand = new RelayCommand(AddStartupYouTubeMusic);
        RemoveSelectedStartupAppCommand = new RelayCommand(RemoveSelectedStartupApp, () => SelectedStartupApp is not null);
        DuplicateSelectedStartupAppCommand = new RelayCommand(DuplicateSelectedStartupApp, () => SelectedStartupApp is not null);
        BrowseStartupAppPathCommand = new RelayCommand(BrowseSelectedStartupAppPath, () => SelectedStartupApp is not null);
        AddChromeStartupAppCommand = new RelayCommand(AddChromeStartupApp);
        AddDiscordStartupAppCommand = new RelayCommand(AddDiscordStartupApp);
        AddSpotifyStartupAppCommand = new RelayCommand(AddSpotifyStartupApp);
        AddCommandEditorCommand = new RelayCommand(AddCommandEditor);
        RemoveSelectedCommandCommand = new RelayCommand(RemoveSelectedCommand, () => SelectedCommand is not null);
        AddActionCommand = new RelayCommand(AddAction, () => SelectedCommand is not null);
        RemoveSelectedActionCommand = new RelayCommand(RemoveSelectedAction, () => SelectedAction is not null);
        BrowseSelectedActionPathCommand = new RelayCommand(BrowseSelectedActionPath, () => SelectedAction is not null);
        OpenLogsFolderCommand = new RelayCommand(OpenLogsFolder);
        RefreshLogsCommand = new RelayCommand(RefreshLogs);
    }

    public ObservableCollection<EditableCommandViewModel> Commands { get; } = [];

    public ObservableCollection<EditableStartupAppViewModel> StartupApps { get; } = [];

    public ObservableCollection<string> RecentLogs { get; } = [];

    public ObservableCollection<string> ValidationIssues { get; } = [];

    public ObservableCollection<ActionType> AvailableActionTypes { get; } =
    [
        ActionType.OpenApp,
        ActionType.OpenUrl,
        ActionType.OpenYouTubeMusic,
        ActionType.SmartHomeCommand,
        ActionType.HomeAssistantWebhook
    ];

    public ObservableCollection<ActionType> AvailableStartupActionTypes { get; } =
    [
        ActionType.OpenApp,
        ActionType.OpenUrl,
        ActionType.OpenYouTubeMusic
    ];

    public ObservableCollection<SmartHomeBridgeType> AvailableSmartHomeProviders { get; } =
    [
        SmartHomeBridgeType.HomeAssistant,
        SmartHomeBridgeType.Mqtt
    ];

    public ObservableCollection<SmartHomeBridgeType> AvailablePreferredBridges { get; } =
        new(Enum.GetValues<SmartHomeBridgeType>());

    public ObservableCollection<AutostartMethod> AvailableAutostartMethods { get; } =
        new(Enum.GetValues<AutostartMethod>());

    public AsyncCommand ReloadCommand { get; }

    public AsyncCommand ApplySettingsCommand { get; }

    public AsyncCommand TestSelectedCommandCommand { get; }

    public AsyncCommand PreviewVoiceResponseCommand { get; }

    public AsyncCommand RunStartupAppsCommand { get; }

    public RelayCommand AddStartupAppCommand { get; }

    public RelayCommand AddBlankStartupAppCommand { get; }

    public RelayCommand AddStartupUrlCommand { get; }

    public RelayCommand AddStartupGoogleSearchCommand { get; }

    public RelayCommand AddStartupYouTubeMusicCommand { get; }

    public RelayCommand RemoveSelectedStartupAppCommand { get; }

    public RelayCommand DuplicateSelectedStartupAppCommand { get; }

    public RelayCommand BrowseStartupAppPathCommand { get; }

    public RelayCommand AddChromeStartupAppCommand { get; }

    public RelayCommand AddDiscordStartupAppCommand { get; }

    public RelayCommand AddSpotifyStartupAppCommand { get; }

    public RelayCommand AddCommandEditorCommand { get; }

    public RelayCommand RemoveSelectedCommandCommand { get; }

    public RelayCommand AddActionCommand { get; }

    public RelayCommand RemoveSelectedActionCommand { get; }

    public RelayCommand BrowseSelectedActionPathCommand { get; }

    public RelayCommand OpenLogsFolderCommand { get; }

    public RelayCommand RefreshLogsCommand { get; }

    public EditableStartupAppViewModel? SelectedStartupApp
    {
        get => _selectedStartupApp;
        set
        {
            if (SetProperty(ref _selectedStartupApp, value))
            {
                OnPropertyChanged(nameof(HasSelectedStartupApp));
                RemoveSelectedStartupAppCommand.RaiseCanExecuteChanged();
                DuplicateSelectedStartupAppCommand.RaiseCanExecuteChanged();
                BrowseStartupAppPathCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public EditableCommandViewModel? SelectedCommand
    {
        get => _selectedCommand;
        set
        {
            if (SetProperty(ref _selectedCommand, value))
            {
                SelectedAction = value?.Actions.FirstOrDefault();
                OnPropertyChanged(nameof(HasSelectedCommand));
                RemoveSelectedCommandCommand.RaiseCanExecuteChanged();
                AddActionCommand.RaiseCanExecuteChanged();
                TestSelectedCommandCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public EditableActionViewModel? SelectedAction
    {
        get => _selectedAction;
        set
        {
            if (SetProperty(ref _selectedAction, value))
            {
                OnPropertyChanged(nameof(HasSelectedAction));
                RemoveSelectedActionCommand.RaiseCanExecuteChanged();
                BrowseSelectedActionPathCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool HasSelectedStartupApp => SelectedStartupApp is not null;

    public bool HasSelectedCommand => SelectedCommand is not null;

    public bool HasSelectedAction => SelectedAction is not null;

    public bool AgentEnabled
    {
        get => _agentEnabled;
        set
        {
            if (SetProperty(ref _agentEnabled, value))
            {
                OnPropertyChanged(nameof(AgentStatus));
                UpdateRuntimeStatus();
            }
        }
    }

    public bool StartWithWindows
    {
        get => _startWithWindows;
        set => SetProperty(ref _startWithWindows, value);
    }

    public AutostartMethod PreferredAutostartMethod
    {
        get => _preferredAutostartMethod;
        set => SetProperty(ref _preferredAutostartMethod, value);
    }

    public bool VoiceEnabled
    {
        get => _voiceEnabled;
        set
        {
            if (SetProperty(ref _voiceEnabled, value))
            {
                UpdateRuntimeStatus();
            }
        }
    }

    public string VoiceRecognitionCulture
    {
        get => _voiceRecognitionCulture;
        set => SetProperty(ref _voiceRecognitionCulture, value);
    }

    public string VoiceWakePhrasesText
    {
        get => _voiceWakePhrasesText;
        set => SetProperty(ref _voiceWakePhrasesText, value);
    }

    public bool VoiceRequireWakePhrase
    {
        get => _voiceRequireWakePhrase;
        set => SetProperty(ref _voiceRequireWakePhrase, value);
    }

    public double VoiceMinimumConfidence
    {
        get => _voiceMinimumConfidence;
        set => SetProperty(ref _voiceMinimumConfidence, value);
    }

    public bool VoiceResponsesEnabled
    {
        get => _voiceResponsesEnabled;
        set => SetProperty(ref _voiceResponsesEnabled, value);
    }

    public int VoiceResponseVolume
    {
        get => _voiceResponseVolume;
        set => SetProperty(ref _voiceResponseVolume, value);
    }

    public bool ClapEnabled
    {
        get => _clapEnabled;
        set
        {
            if (SetProperty(ref _clapEnabled, value))
            {
                UpdateRuntimeStatus();
            }
        }
    }

    public double ClapSensitivityThreshold
    {
        get => _clapSensitivityThreshold;
        set => SetProperty(ref _clapSensitivityThreshold, value);
    }

    public int ClapDebounceMilliseconds
    {
        get => _clapDebounceMilliseconds;
        set => SetProperty(ref _clapDebounceMilliseconds, value);
    }

    public int ClapSequenceTimeoutMilliseconds
    {
        get => _clapSequenceTimeoutMilliseconds;
        set => SetProperty(ref _clapSequenceTimeoutMilliseconds, value);
    }

    public bool ClapCalibrationEnabled
    {
        get => _clapCalibrationEnabled;
        set => SetProperty(ref _clapCalibrationEnabled, value);
    }

    public int ClapCalibrationDurationSeconds
    {
        get => _clapCalibrationDurationSeconds;
        set => SetProperty(ref _clapCalibrationDurationSeconds, value);
    }

    public double ClapCalibrationMultiplier
    {
        get => _clapCalibrationMultiplier;
        set => SetProperty(ref _clapCalibrationMultiplier, value);
    }

    public bool ClapTestModeEnabled
    {
        get => _clapTestModeEnabled;
        set => SetProperty(ref _clapTestModeEnabled, value);
    }

    public bool HomeAssistantEnabled
    {
        get => _homeAssistantEnabled;
        set => SetProperty(ref _homeAssistantEnabled, value);
    }

    public string HomeAssistantBaseUrl
    {
        get => _homeAssistantBaseUrl;
        set => SetProperty(ref _homeAssistantBaseUrl, value);
    }

    public string HomeAssistantTokenEnvironmentVariable
    {
        get => _homeAssistantTokenEnvironmentVariable;
        set => SetProperty(ref _homeAssistantTokenEnvironmentVariable, value);
    }

    public int HomeAssistantApiTimeoutSeconds
    {
        get => _homeAssistantApiTimeoutSeconds;
        set => SetProperty(ref _homeAssistantApiTimeoutSeconds, value);
    }

    public int HomeAssistantWebhookTimeoutSeconds
    {
        get => _homeAssistantWebhookTimeoutSeconds;
        set => SetProperty(ref _homeAssistantWebhookTimeoutSeconds, value);
    }

    public bool MqttEnabled
    {
        get => _mqttEnabled;
        set => SetProperty(ref _mqttEnabled, value);
    }

    public string MqttHost
    {
        get => _mqttHost;
        set => SetProperty(ref _mqttHost, value);
    }

    public int MqttPort
    {
        get => _mqttPort;
        set => SetProperty(ref _mqttPort, value);
    }

    public string MqttClientId
    {
        get => _mqttClientId;
        set => SetProperty(ref _mqttClientId, value);
    }

    public int MqttKeepAliveSeconds
    {
        get => _mqttKeepAliveSeconds;
        set => SetProperty(ref _mqttKeepAliveSeconds, value);
    }

    public string MqttUsernameEnvironmentVariable
    {
        get => _mqttUsernameEnvironmentVariable;
        set => SetProperty(ref _mqttUsernameEnvironmentVariable, value);
    }

    public string MqttPasswordEnvironmentVariable
    {
        get => _mqttPasswordEnvironmentVariable;
        set => SetProperty(ref _mqttPasswordEnvironmentVariable, value);
    }

    public SmartHomeBridgeType PreferredBridge
    {
        get => _preferredBridge;
        set => SetProperty(ref _preferredBridge, value);
    }

    public bool AllowUnsafeOperationsWithoutConfirmation
    {
        get => _allowUnsafeOperationsWithoutConfirmation;
        set => SetProperty(ref _allowUnsafeOperationsWithoutConfirmation, value);
    }

    public string AgentStatus => AgentEnabled ? "Agente ativo" : "Agente pausado";

    public string LastCommandResult
    {
        get => _lastCommandResult;
        private set => SetProperty(ref _lastCommandResult, value);
    }

    public string MicrophoneStatus
    {
        get => _microphoneStatus;
        private set => SetProperty(ref _microphoneStatus, value);
    }

    public string VoiceStatus
    {
        get => _voiceStatus;
        private set => SetProperty(ref _voiceStatus, value);
    }

    public string HomeAssistantStatus
    {
        get => _homeAssistantStatus;
        private set => SetProperty(ref _homeAssistantStatus, value);
    }

    public string MqttStatus
    {
        get => _mqttStatus;
        private set => SetProperty(ref _mqttStatus, value);
    }

    public string AutostartStatus
    {
        get => _autostartStatus;
        private set => SetProperty(ref _autostartStatus, value);
    }

    public string InterfaceSummary =>
        "Edite apps, comandos, voz e casa inteligente por aqui. O JSON continua sendo salvo automaticamente, mas nao precisa mais ser alterado manualmente.";

    public async Task InitializeAsync()
    {
        await ReloadAsync();
    }

    public async Task RunStartupAppsAsync()
    {
        await _startupAppRunner.RunAsync(StartupApps.Select(item => item.ToModel()));
        LastCommandResult = "Apps de inicializacao executados.";
        RefreshLogs();
    }

    private async Task ReloadAsync()
    {
        _settings = await _settingsStore.LoadAsync();
        PopulateFromSettings(_settings);
        await _inputCoordinator.ApplySettingsAsync(_settings);

        ReplaceCollection(ValidationIssues, _validator.Validate(_settings).Errors);

        var autostart = await _autostartService.GetStatusAsync();
        AutostartStatus = autostart.Description;
        HomeAssistantStatus = HomeAssistantEnabled ? "REST + webhook configurados" : "Desativado.";
        MqttStatus = MqttEnabled ? $"Broker {MqttHost}:{MqttPort}" : "Desativado.";

        UpdateRuntimeStatus();
        RefreshLogs();
    }

    private async Task ApplySettingsAsync()
    {
        var updatedSettings = BuildSettingsFromEditors();
        var validation = _validator.Validate(updatedSettings);
        ReplaceCollection(ValidationIssues, validation.Errors);

        if (!validation.IsValid)
        {
            LastCommandResult = "Corrija os campos destacados na validacao antes de salvar.";
            return;
        }

        _settings = updatedSettings;
        await _settingsStore.SaveAsync(updatedSettings);

        if (StartWithWindows)
        {
            await _autostartService.EnableAsync(updatedSettings.PreferredAutostartMethod, "--background --startup");
        }
        else
        {
            await _autostartService.DisableAsync();
        }

        _logger.LogInfo("Settings updated from the desktop editor.");
        await ReloadAsync();
        LastCommandResult = "Configuracao aplicada com sucesso.";
    }

    private async Task RunSelectedCommandAsync()
    {
        if (SelectedCommand is null)
        {
            return;
        }

        if (!AgentEnabled)
        {
            LastCommandResult = "O agente esta desativado. Reative antes de testar comandos.";
            return;
        }

        var result = await _commandInputRouter.ExecuteManualAsync(SelectedCommand.ToModel());
        LastCommandResult = result.Succeeded
            ? $"Comando '{result.CommandName}' executado."
            : string.Join(" | ", result.ActionResults.Select(action => action.Message));

        if (result.ActionResults.Any(action => action.ActionType is ActionType.SmartHomeCommand or ActionType.HomeAssistantWebhook))
        {
            HomeAssistantStatus = result.Succeeded ? "Ultima automacao OK" : "Ultima automacao falhou";
        }

        if (result.ActionResults.Any(action => action.ActionType == ActionType.SmartHomeCommand) && MqttEnabled)
        {
            MqttStatus = result.Succeeded ? $"Broker {MqttHost}:{MqttPort}" : "Ultima publicacao falhou";
        }

        RefreshLogs();
    }

    private async Task PreviewVoiceResponseAsync()
    {
        var text = SelectedCommand?.ResponseText;

        if (string.IsNullOrWhiteSpace(text))
        {
            text = "Teste de resposta falada do PC Home Agent.";
        }

        await _inputCoordinator.PreviewVoiceResponseAsync(text);
        LastCommandResult = "Teste de voz reproduzido.";
        RefreshLogs();
    }

    private void AddStartupApp()
    {
        var filePath = PickStartupAppFile("Selecionar app de inicializacao");
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return;
        }

        AddStartupAppFromFile(filePath);
    }

    private void AddBlankStartupApp()
    {
        var startupApp = EditableStartupAppViewModel.CreateDefault();
        startupApp.DelaySeconds = GetSuggestedStartupDelaySeconds();
        StartupApps.Add(startupApp);
        SelectedStartupApp = startupApp;
    }

    private void AddStartupUrl()
    {
        var startupItem = EditableStartupAppViewModel.CreateDefault(ActionType.OpenUrl);
        startupItem.Url = "https://";
        startupItem.DelaySeconds = GetSuggestedStartupDelaySeconds();
        StartupApps.Add(startupItem);
        SelectedStartupApp = startupItem;
    }

    private void AddStartupGoogleSearch()
    {
        var startupItem = EditableStartupAppViewModel.CreateDefault(ActionType.OpenUrl);
        startupItem.Name = "Busca Google";
        startupItem.Url = "https://www.google.com/search?q=";
        startupItem.DelaySeconds = GetSuggestedStartupDelaySeconds();
        StartupApps.Add(startupItem);
        SelectedStartupApp = startupItem;
    }

    private void AddStartupYouTubeMusic()
    {
        var startupItem = EditableStartupAppViewModel.CreateDefault(ActionType.OpenYouTubeMusic);
        startupItem.Name = "YouTube Music";
        startupItem.SearchText = "playlist foco";
        startupItem.DelaySeconds = GetSuggestedStartupDelaySeconds();
        StartupApps.Add(startupItem);
        SelectedStartupApp = startupItem;
    }

    private void RemoveSelectedStartupApp()
    {
        if (SelectedStartupApp is null)
        {
            return;
        }

        var index = StartupApps.IndexOf(SelectedStartupApp);
        StartupApps.Remove(SelectedStartupApp);
        SelectedStartupApp = StartupApps.ElementAtOrDefault(Math.Max(0, index - 1));
    }

    private void DuplicateSelectedStartupApp()
    {
        if (SelectedStartupApp is null)
        {
            return;
        }

        var duplicated = SelectedStartupApp.Clone();
        duplicated.DelaySeconds = SelectedStartupApp.DelaySeconds + 5;
        StartupApps.Add(duplicated);
        SelectedStartupApp = duplicated;
    }

    private void BrowseSelectedStartupAppPath()
    {
        if (SelectedStartupApp is null || !SelectedStartupApp.IsOpenAppAction)
        {
            return;
        }

        var filePath = PickStartupAppFile("Selecionar executavel");
        if (!string.IsNullOrWhiteSpace(filePath))
        {
            SelectedStartupApp.ApplyExecutableSelection(filePath);
        }
    }

    private void AddChromeStartupApp()
    {
        AddKnownStartupApp(
            "Chrome",
            ResolveExistingFile(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Google", "Chrome", "Application", "chrome.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Google", "Chrome", "Application", "chrome.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Google", "Chrome", "Application", "chrome.exe")));
    }

    private void AddDiscordStartupApp()
    {
        AddKnownStartupApp(
            "Discord",
            ResolveExistingFile(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Discord", "Update.exe")),
            "--processStart Discord.exe");
    }

    private void AddSpotifyStartupApp()
    {
        AddKnownStartupApp(
            "Spotify",
            ResolveExistingFile(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Spotify", "Spotify.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", "Spotify.exe")));
    }

    private void AddCommandEditor()
    {
        var command = EditableCommandViewModel.CreateDefault();
        Commands.Add(command);
        SelectedCommand = command;
    }

    private void RemoveSelectedCommand()
    {
        if (SelectedCommand is null)
        {
            return;
        }

        var index = Commands.IndexOf(SelectedCommand);
        Commands.Remove(SelectedCommand);
        SelectedCommand = Commands.ElementAtOrDefault(Math.Max(0, index - 1));
    }

    private void AddAction()
    {
        if (SelectedCommand is null)
        {
            return;
        }

        var action = EditableActionViewModel.CreateDefault();
        SelectedCommand.Actions.Add(action);
        SelectedAction = action;
    }

    private void RemoveSelectedAction()
    {
        if (SelectedCommand is null || SelectedAction is null)
        {
            return;
        }

        var index = SelectedCommand.Actions.IndexOf(SelectedAction);
        SelectedCommand.Actions.Remove(SelectedAction);
        SelectedAction = SelectedCommand.Actions.ElementAtOrDefault(Math.Max(0, index - 1));
    }

    private void BrowseSelectedActionPath()
    {
        if (SelectedAction is null)
        {
            return;
        }

        var dialog = CreateExecutablePicker();
        if (dialog.ShowDialog() == true)
        {
            SelectedAction.Path = dialog.FileName;
        }
    }

    private void OpenLogsFolder()
    {
        var directory = Path.GetDirectoryName(_logger.LogFilePath) ?? AppContext.BaseDirectory;
        Process.Start(new ProcessStartInfo
        {
            FileName = directory,
            UseShellExecute = true
        });
    }

    private void RefreshLogs()
    {
        ReplaceCollection(RecentLogs, _logFileReader.ReadRecent());
    }

    private void OnInputCoordinatorStatusChanged(object? sender, EventArgs e)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null)
        {
            UpdateRuntimeStatus();
            RefreshLogs();
            return;
        }

        _ = dispatcher.InvokeAsync(() =>
        {
            UpdateRuntimeStatus();
            RefreshLogs();
        });
    }

    private void UpdateRuntimeStatus()
    {
        var snapshot = _inputCoordinator.GetSnapshot();
        var voiceActivationPending = VoiceEnabled && !_settings.Voice.Enabled;
        var voiceDeactivationPending = !VoiceEnabled && _settings.Voice.Enabled;

        if (voiceActivationPending)
        {
            VoiceStatus = "Ativacao pendente. Salve para aplicar.";
        }
        else if (voiceDeactivationPending)
        {
            VoiceStatus = "Desativacao pendente. Salve para aplicar.";
        }
        else
        {
            VoiceStatus = VoiceEnabled
                ? snapshot.Voice.StatusMessage
                : "Desativado.";
        }

        if (!AgentEnabled || (!VoiceEnabled && !ClapEnabled))
        {
            MicrophoneStatus = "Desativado.";
            return;
        }

        if (snapshot.Audio.IsCalibrating)
        {
            MicrophoneStatus = "Microfone ativo. Calibrando deteccao de palmas.";
            return;
        }

        if (snapshot.Audio.IsRunning || snapshot.Voice.IsRunning)
        {
            MicrophoneStatus = "Microfone ativo.";
            return;
        }

        MicrophoneStatus = ClapEnabled
            ? snapshot.Audio.StatusMessage
            : snapshot.Voice.StatusMessage;
    }

    private void PopulateFromSettings(AgentSettings settings)
    {
        AgentEnabled = settings.AgentEnabled;
        StartWithWindows = settings.StartWithWindows;
        PreferredAutostartMethod = settings.PreferredAutostartMethod;

        VoiceEnabled = settings.Voice.Enabled;
        VoiceRecognitionCulture = settings.Voice.RecognitionCulture;
        VoiceWakePhrasesText = string.Join(Environment.NewLine, settings.Voice.WakePhrases);
        VoiceRequireWakePhrase = settings.Voice.RequireWakePhrase;
        VoiceMinimumConfidence = settings.Voice.MinimumConfidence;
        VoiceResponsesEnabled = settings.Voice.ResponsesEnabled;
        VoiceResponseVolume = settings.Voice.ResponseVolume;

        ClapEnabled = settings.ClapDetection.Enabled;
        ClapSensitivityThreshold = settings.ClapDetection.SensitivityThreshold;
        ClapDebounceMilliseconds = settings.ClapDetection.DebounceMilliseconds;
        ClapSequenceTimeoutMilliseconds = settings.ClapDetection.SequenceTimeoutMilliseconds;
        ClapCalibrationEnabled = settings.ClapDetection.CalibrationEnabled;
        ClapCalibrationDurationSeconds = settings.ClapDetection.CalibrationDurationSeconds;
        ClapCalibrationMultiplier = settings.ClapDetection.CalibrationMultiplier;
        ClapTestModeEnabled = settings.ClapDetection.TestModeEnabled;

        HomeAssistantEnabled = settings.HomeAssistant.Enabled;
        HomeAssistantBaseUrl = settings.HomeAssistant.BaseUrl;
        HomeAssistantTokenEnvironmentVariable = settings.HomeAssistant.TokenEnvironmentVariable;
        HomeAssistantApiTimeoutSeconds = settings.HomeAssistant.ApiTimeoutSeconds;
        HomeAssistantWebhookTimeoutSeconds = settings.HomeAssistant.WebhookTimeoutSeconds;

        MqttEnabled = settings.Mqtt.Enabled;
        MqttHost = settings.Mqtt.Host;
        MqttPort = settings.Mqtt.Port;
        MqttClientId = settings.Mqtt.ClientId;
        MqttKeepAliveSeconds = settings.Mqtt.KeepAliveSeconds;
        MqttUsernameEnvironmentVariable = settings.Mqtt.UsernameEnvironmentVariable ?? string.Empty;
        MqttPasswordEnvironmentVariable = settings.Mqtt.PasswordEnvironmentVariable ?? string.Empty;

        PreferredBridge = settings.SmartHomeBridge.PreferredBridge;
        AllowUnsafeOperationsWithoutConfirmation = settings.SmartHomeBridge.AllowUnsafeOperationsWithoutConfirmation;

        ReplaceCollection(StartupApps, settings.StartupApps.Select(EditableStartupAppViewModel.FromModel));
        ReplaceCollection(Commands, settings.Commands.Select(EditableCommandViewModel.FromModel));

        if (StartupApps.Count == 0)
        {
            StartupApps.Add(EditableStartupAppViewModel.CreateDefault());
        }

        if (Commands.Count == 0)
        {
            Commands.Add(EditableCommandViewModel.CreateDefault());
        }

        SelectedStartupApp = StartupApps.FirstOrDefault();
        SelectedCommand = Commands.FirstOrDefault();
    }

    private AgentSettings BuildSettingsFromEditors()
    {
        return new AgentSettings
        {
            AgentEnabled = AgentEnabled,
            StartWithWindows = StartWithWindows,
            PreferredAutostartMethod = PreferredAutostartMethod,
            StartupApps = StartupApps.Select(item => item.ToModel()).ToList(),
            Commands = Commands.Select(command => command.ToModel()).ToList(),
            Voice = new VoiceSettings
            {
                Enabled = VoiceEnabled,
                Provider = VoiceProviderType.WindowsSpeech,
                RecognitionCulture = VoiceRecognitionCulture.Trim(),
                WakePhrases = SplitLines(VoiceWakePhrasesText),
                RequireWakePhrase = VoiceRequireWakePhrase,
                MinimumConfidence = VoiceMinimumConfidence,
                ResponsesEnabled = VoiceResponsesEnabled,
                ResponseVolume = VoiceResponseVolume
            },
            ClapDetection = new ClapSettings
            {
                Enabled = ClapEnabled,
                SensitivityThreshold = ClapSensitivityThreshold,
                DebounceMilliseconds = ClapDebounceMilliseconds,
                SequenceTimeoutMilliseconds = ClapSequenceTimeoutMilliseconds,
                CalibrationEnabled = ClapCalibrationEnabled,
                CalibrationDurationSeconds = ClapCalibrationDurationSeconds,
                CalibrationMultiplier = ClapCalibrationMultiplier,
                TestModeEnabled = ClapTestModeEnabled
            },
            HomeAssistant = new HomeAssistantSettings
            {
                Enabled = HomeAssistantEnabled,
                BaseUrl = HomeAssistantBaseUrl.Trim(),
                TokenEnvironmentVariable = HomeAssistantTokenEnvironmentVariable.Trim(),
                ApiTimeoutSeconds = HomeAssistantApiTimeoutSeconds,
                WebhookTimeoutSeconds = HomeAssistantWebhookTimeoutSeconds
            },
            Mqtt = new MqttSettings
            {
                Enabled = MqttEnabled,
                Host = MqttHost.Trim(),
                Port = MqttPort,
                ClientId = MqttClientId.Trim(),
                KeepAliveSeconds = MqttKeepAliveSeconds,
                UsernameEnvironmentVariable = NullIfWhiteSpace(MqttUsernameEnvironmentVariable),
                PasswordEnvironmentVariable = NullIfWhiteSpace(MqttPasswordEnvironmentVariable)
            },
            SmartHomeBridge = new SmartHomeBridgeSettings
            {
                PreferredBridge = PreferredBridge,
                AllowUnsafeOperationsWithoutConfirmation = AllowUnsafeOperationsWithoutConfirmation
            },
            Logging = _settings.Logging,
            Security = _settings.Security
        };
    }

    private void AddKnownStartupApp(string displayName, string? resolvedPath, string? arguments = null)
    {
        if (string.IsNullOrWhiteSpace(resolvedPath))
        {
            resolvedPath = PickStartupAppFile($"Nao encontrei {displayName}. Selecione o executavel");
            if (string.IsNullOrWhiteSpace(resolvedPath))
            {
                return;
            }
        }

        AddStartupAppFromFile(resolvedPath, arguments, displayName);
    }

    private void AddStartupAppFromFile(string filePath, string? arguments = null, string? displayName = null)
    {
        var startupApp = EditableStartupAppViewModel.CreateFromExecutable(filePath, arguments);
        startupApp.DelaySeconds = GetSuggestedStartupDelaySeconds();

        if (!string.IsNullOrWhiteSpace(displayName))
        {
            startupApp.Name = displayName;
        }

        StartupApps.Add(startupApp);
        SelectedStartupApp = startupApp;
    }

    private int GetSuggestedStartupDelaySeconds()
    {
        return StartupApps.Count == 0
            ? 0
            : StartupApps.Max(item => item.DelaySeconds) + 5;
    }

    private static string? ResolveExistingFile(params string[] candidates)
    {
        return candidates.FirstOrDefault(File.Exists);
    }

    private static string? PickStartupAppFile(string title)
    {
        var dialog = CreateExecutablePicker(title);
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    private static Microsoft.Win32.OpenFileDialog CreateExecutablePicker(string title = "Selecionar arquivo")
    {
        return new Microsoft.Win32.OpenFileDialog
        {
            Title = title,
            Filter = "Apps e atalhos|*.exe;*.bat;*.cmd;*.lnk|Todos os arquivos|*.*",
            CheckFileExists = true
        };
    }

    private static List<string> SplitLines(string source)
    {
        return source
            .Replace("\r", string.Empty)
            .Split(['\n', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string? NullIfWhiteSpace(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static void ReplaceCollection<T>(ObservableCollection<T> collection, IEnumerable<T> items)
    {
        collection.Clear();

        foreach (var item in items)
        {
            collection.Add(item);
        }
    }
}
