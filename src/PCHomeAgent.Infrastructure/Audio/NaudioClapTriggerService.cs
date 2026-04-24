#if WINDOWS
using NAudio.Wave;
using PCHomeAgent.Core.Audio;
using PCHomeAgent.Core.Configuration;
using PCHomeAgent.Core.Execution;

namespace PCHomeAgent.Infrastructure.Audio;

public sealed class NaudioClapTriggerService : IAudioTriggerService
{
    private readonly object _syncRoot = new();
    private readonly IAgentLogger _logger;
    private WaveInEvent? _waveIn;
    private ClapSequenceDetector? _detector;
    private ClapSettings _settings = new();
    private AudioTriggerStatus _status = new();
    private List<double> _calibrationSamples = [];
    private DateTimeOffset? _calibrationStartedAt;
    private double _effectiveThreshold;

    public NaudioClapTriggerService(IAgentLogger logger)
    {
        _logger = logger;
        _effectiveThreshold = _settings.SensitivityThreshold;
        _status = CreateStatus(isEnabled: false, isRunning: false, isCalibrating: false, "Deteccao de palmas desativada.");
    }

    public event EventHandler<ClapDetectedEventArgs>? ClapDetected;

    public event EventHandler<ClapSequenceDetectedEventArgs>? SequenceDetected;

    public AudioTriggerStatus Status
    {
        get
        {
            lock (_syncRoot)
            {
                return _status;
            }
        }
    }

    public async Task ApplyConfigurationAsync(ClapSettings settings, CancellationToken cancellationToken = default)
    {
        _settings = settings;

        if (!settings.Enabled)
        {
            await StopAsync(cancellationToken);
            SetStatus(isEnabled: false, isRunning: false, isCalibrating: false, "Deteccao de palmas desativada.");
            return;
        }

        await Task.Run(StartOrRestart, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            StopCapture();
            SetStatus(
                isEnabled: _settings.Enabled,
                isRunning: false,
                isCalibrating: false,
                _settings.Enabled ? "Microfone parado." : "Deteccao de palmas desativada.");
        }, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }

    private void StartOrRestart()
    {
        StopCapture();

        if (WaveIn.DeviceCount <= 0)
        {
            SetStatus(isEnabled: true, isRunning: false, isCalibrating: false, "Nenhum microfone de captura foi encontrado.");
            _logger.LogWarning("Clap detection could not start because no microphone device was found.");
            return;
        }

        try
        {
            lock (_syncRoot)
            {
                _calibrationSamples = [];
                _calibrationStartedAt = _settings.CalibrationEnabled ? DateTimeOffset.Now : null;
                _effectiveThreshold = _settings.SensitivityThreshold;
                _detector = _settings.CalibrationEnabled ? null : CreateDetector(_effectiveThreshold);

                _waveIn = new WaveInEvent
                {
                    BufferMilliseconds = 50,
                    DeviceNumber = 0,
                    WaveFormat = new WaveFormat(16_000, 16, 1)
                };

                _waveIn.DataAvailable += OnDataAvailable;
                _waveIn.RecordingStopped += OnRecordingStopped;
                _waveIn.StartRecording();
            }

            var statusMessage = _settings.CalibrationEnabled
                ? $"Microfone ativo. Calibrando por {_settings.CalibrationDurationSeconds} s."
                : $"Microfone ativo. Threshold {_effectiveThreshold:0.00}.";
            SetStatus(isEnabled: true, isRunning: true, isCalibrating: _settings.CalibrationEnabled, statusMessage);
            _logger.LogInfo("Clap detection started.");
        }
        catch (Exception exception)
        {
            SetStatus(isEnabled: true, isRunning: false, isCalibrating: false, "Falha ao iniciar a captura de audio.");
            _logger.LogError("Failed to start clap detection.", exception);
        }
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs eventArgs)
    {
        var peakAmplitude = CalculatePeakAmplitude(eventArgs.Buffer, eventArgs.BytesRecorded);
        var timestamp = DateTimeOffset.Now;

        if (TryCompleteCalibration(peakAmplitude, timestamp))
        {
            return;
        }

        ClapSampleResult? analysis;
        lock (_syncRoot)
        {
            analysis = _detector?.ProcessSample(peakAmplitude, timestamp);
        }

        if (analysis is null)
        {
            return;
        }

        if (analysis.Value.CompletedSequenceCount is int completedSequenceCount)
        {
            SetStatus(
                isEnabled: true,
                isRunning: true,
                isCalibrating: false,
                $"Sequencia de palmas concluida: {completedSequenceCount}.",
                lastCompletedSequenceCount: completedSequenceCount);
            _logger.LogInfo($"Clap sequence completed: {completedSequenceCount}.");
            SequenceDetected?.Invoke(this, new ClapSequenceDetectedEventArgs(completedSequenceCount, timestamp));
        }

        if (!analysis.Value.ClapDetected)
        {
            return;
        }

        SetStatus(
            isEnabled: true,
            isRunning: true,
            isCalibrating: false,
            $"Palma detectada. Sequencia atual {analysis.Value.CurrentSequenceCount}.",
            lastClapDetectedAt: timestamp);

        if (_settings.TestModeEnabled)
        {
            _logger.LogInfo(
                $"Clap test mode: clap detected. peak={peakAmplitude:0.000}, threshold={_effectiveThreshold:0.000}, sequence={analysis.Value.CurrentSequenceCount}.");
        }

        ClapDetected?.Invoke(
            this,
            new ClapDetectedEventArgs(
                peakAmplitude,
                _effectiveThreshold,
                analysis.Value.CurrentSequenceCount,
                timestamp));
    }

    private bool TryCompleteCalibration(double peakAmplitude, DateTimeOffset timestamp)
    {
        if (!_settings.CalibrationEnabled)
        {
            return false;
        }

        bool shouldFinalize = false;

        lock (_syncRoot)
        {
            if (_calibrationStartedAt is null)
            {
                return false;
            }

            _calibrationSamples.Add(peakAmplitude);
            shouldFinalize = timestamp - _calibrationStartedAt >= TimeSpan.FromSeconds(_settings.CalibrationDurationSeconds);
            if (!shouldFinalize)
            {
                return true;
            }

            _effectiveThreshold = CalculateEffectiveThreshold(_settings, _calibrationSamples);
            _detector = CreateDetector(_effectiveThreshold);
            _calibrationStartedAt = null;
            _calibrationSamples = [];
        }

        SetStatus(
            isEnabled: true,
            isRunning: true,
            isCalibrating: false,
            $"Calibracao concluida. Threshold efetivo {_effectiveThreshold:0.00}.");
        _logger.LogInfo($"Clap detection calibrated. Effective threshold {_effectiveThreshold:0.000}.");
        return true;
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs eventArgs)
    {
        if (eventArgs.Exception is null)
        {
            return;
        }

        SetStatus(isEnabled: _settings.Enabled, isRunning: false, isCalibrating: false, "Captura de audio interrompida com erro.");
        _logger.LogError("Clap detection recording stopped unexpectedly.", eventArgs.Exception);
    }

    private void StopCapture()
    {
        WaveInEvent? waveIn;

        lock (_syncRoot)
        {
            waveIn = _waveIn;
            _waveIn = null;
            _detector = null;
            _calibrationStartedAt = null;
            _calibrationSamples = [];
        }

        if (waveIn is null)
        {
            return;
        }

        try
        {
            waveIn.DataAvailable -= OnDataAvailable;
            waveIn.RecordingStopped -= OnRecordingStopped;
            waveIn.StopRecording();
        }
        catch (Exception exception)
        {
            _logger.LogWarning($"Clap detection stop raised an exception: {exception.Message}");
        }
        finally
        {
            waveIn.Dispose();
        }
    }

    private ClapSequenceDetector CreateDetector(double threshold)
    {
        return new ClapSequenceDetector(
            new ClapSettings
            {
                Enabled = true,
                SensitivityThreshold = threshold,
                DebounceMilliseconds = _settings.DebounceMilliseconds,
                SequenceTimeoutMilliseconds = _settings.SequenceTimeoutMilliseconds
            });
    }

    private AudioTriggerStatus CreateStatus(
        bool isEnabled,
        bool isRunning,
        bool isCalibrating,
        string message,
        DateTimeOffset? lastClapDetectedAt = null,
        int? lastCompletedSequenceCount = null)
    {
        var current = _status;

        return new AudioTriggerStatus
        {
            IsEnabled = isEnabled,
            IsRunning = isRunning,
            IsCalibrating = isCalibrating,
            EffectiveSensitivityThreshold = _effectiveThreshold,
            LastClapDetectedAt = lastClapDetectedAt ?? current.LastClapDetectedAt,
            LastCompletedSequenceCount = lastCompletedSequenceCount ?? current.LastCompletedSequenceCount,
            StatusMessage = message
        };
    }

    private void SetStatus(
        bool isEnabled,
        bool isRunning,
        bool isCalibrating,
        string message,
        DateTimeOffset? lastClapDetectedAt = null,
        int? lastCompletedSequenceCount = null)
    {
        lock (_syncRoot)
        {
            _status = CreateStatus(
                isEnabled,
                isRunning,
                isCalibrating,
                message,
                lastClapDetectedAt,
                lastCompletedSequenceCount);
        }
    }

    private static double CalculatePeakAmplitude(byte[] buffer, int bytesRecorded)
    {
        var peakAmplitude = 0d;

        for (var index = 0; index + 1 < bytesRecorded; index += 2)
        {
            var sample = BitConverter.ToInt16(buffer, index);
            var normalized = Math.Abs(sample / 32768d);
            peakAmplitude = Math.Max(peakAmplitude, normalized);
        }

        return peakAmplitude;
    }

    private static double CalculateEffectiveThreshold(ClapSettings settings, IReadOnlyList<double> calibrationSamples)
    {
        if (calibrationSamples.Count == 0)
        {
            return settings.SensitivityThreshold;
        }

        var ordered = calibrationSamples.OrderBy(sample => sample).ToArray();
        var percentileIndex = (int)Math.Floor((ordered.Length - 1) * 0.85);
        var referenceLevel = ordered[Math.Clamp(percentileIndex, 0, ordered.Length - 1)];
        var calibratedThreshold = referenceLevel * settings.CalibrationMultiplier;
        return Math.Clamp(Math.Max(settings.SensitivityThreshold, calibratedThreshold), 0.01, 1.0);
    }
}
#endif
