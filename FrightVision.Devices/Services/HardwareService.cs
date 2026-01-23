using FrightVision.Agents;
using FrightVision.Data;
using FrightVision.Data.Model;
using FrightVision.Devices;
using FrightVision.Devices.RfidReaders;
using FrightVision.Devices.RfidReaders.Dummy;
using FrightVision.Devices.RfidReaders.SysIOT;
using FrightVision.Models;
using Microsoft.Extensions.Logging;
using Xabe.FFmpeg.Exceptions;

namespace FrightVision.Services
{
    public class HardwareService
    {
        #region Members

        ILogger _logger;

        readonly int PreviewRefreshIntervalSeconds = 30;

        readonly int ReaderConnectionRetryIntervalSeconds = 5;

        readonly System.Timers.Timer _previewRefreshTimer;

        readonly string LogPrefix;

        #endregion

        #region Properties

        private bool _isHardwareFaulted => ((Camera.Status | Recorder.Status | Reader.Status) & DeviceStatus.Error) == DeviceStatus.Error;

        public bool IsShutdown => (Camera.Status & Recorder.Status & Reader.Status & DeviceStatus.Disconnected) == DeviceStatus.Disconnected;

        public SceneEntity Scene { get; }

        public ShiftEntity Shift { get; }

        public ReaderAgent Reader { get; set; }

        public CameraAgent Camera { get; set; }

        public RecordingAgent Recorder { get; set; }

        public string ErrorMessage { get; private set; } = string.Empty;

        #endregion

        public event Action<HardwareControlProgress> HardwareControlProgressChanged = delegate { };

        public enum HardwareControlProgress
        {
            Errored = -1,
            None = 0,
            Stopping,
            Initialising,
            RestartingReader,
            Starting,
            Completed
        }

        public HardwareService(SceneEntity scene, ShiftEntity shift, ILogger logger)
        {
            _logger = logger;

            using (var db = new DatabaseContext())
            {
                db.Attach(scene);

                db.Entry(scene).Reference(s => s.ReaderConfig).Load();
                db.Entry(scene).Reference(s => s.CameraConfig).Load();
            }

            Scene = scene;
            Shift = shift;
            Camera = new CameraAgent(Scene, _logger);
            Recorder = new RecordingAgent(Shift, Scene, _logger);
            Reader = new ReaderAgent(Shift, Scene, _logger);

            //todo: It would be better to resolve the camera blackouts at source
            _previewRefreshTimer = new System.Timers.Timer(PreviewRefreshIntervalSeconds * 1000);
            _previewRefreshTimer.Elapsed += OnPreviewRefresh;

            Recorder.RecordingFaulted += OnRecordingFaulted;
            Reader.ReaderFaulted += OnReaderFaulted;

            LogPrefix = $"[{Scene.Description}] [HardwareService] ";
        }

        public async void PowerToggle()
        {
            bool _isHardwareDisconnected = (Camera.Status & Recorder.Status & Reader.Status & DeviceStatus.Disconnected) == DeviceStatus.Disconnected;

            _logger.LogInformation(LogPrefix + $"User toggled the power to {(_isHardwareDisconnected ? "ON" : "OFF")}");

            if (_isHardwareDisconnected)
            {
                await ExecuteControlMessage(AppSignal.Startup);
            }
            else
            {
                await ExecuteControlMessage(AppSignal.UserShutdown);
            }
        }

        public async Task ExecuteControlMessage(AppSignal signal)
        {
            try
            {
                switch (signal)
                {
                    case AppSignal.Startup:
                        {
                            HardwareControlProgressChanged(HardwareControlProgress.Initialising);
                            await Camera.InitialiseAsync();
                            await Camera.StartAsync();

                            if (Camera.Status == DeviceStatus.Unknown ||
                                Camera.Status == DeviceStatus.Disconnected)
                            {
                                //Don't persist with start up if Camera is not available
                                return;
                            }
                            
                            await Recorder.InitialiseAsync();
                            await Reader.InitialiseAsync();

                            HardwareControlProgressChanged(HardwareControlProgress.Starting);
                            await Recorder.StartAsync();
                            await Reader.StartAsync();
                            ErrorMessage = string.Empty;

                            break;
                        }
                    case AppSignal.UserShutdown:
                    case AppSignal.UnexpectedShutdown:
                        {                            
                            HardwareControlProgressChanged(HardwareControlProgress.Stopping);
                            await Reader.StopAsync();
                            await Recorder.StopAsync();
                            await Camera.StopAsync();
                            ErrorMessage = string.Empty;

                            break;
                        }
                    case AppSignal.Unknown:
                    default:
                        {
                            _logger.LogWarning(LogPrefix + $"Received an invalid App Signal: {signal}");
                            break;
                        }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = (ex is DeviceException devEx)
                    ? $"{ex.Message}\r\n{devEx.ErrorDetail}"
                    : $"System Error ({ex.GetType().Name})";

                _logger.LogError(LogPrefix + ErrorMessage);
                _logger.LogDebug(LogPrefix + ex);
            }
            finally
            {
                HardwareControlProgressChanged(_isHardwareFaulted ? HardwareControlProgress.Errored : HardwareControlProgress.Completed);
            }
        }

        public async Task ApplyConfigurationAsync()
        {
            try
            {
                //Reapply configurations from the model
                HardwareControlProgressChanged(HardwareControlProgress.Initialising);

                using (var db = new DatabaseContext())
                {
                    db.Entry(Scene).Reload();
                    db.Entry(Shift).Reload();
                }

                Reader.ReaderFaulted -= OnReaderFaulted;
                Recorder.RecordingFaulted -= OnRecordingFaulted;

                Reader = new ReaderAgent(Shift, Scene, _logger);
                Camera = new CameraAgent(Scene, _logger);
                Recorder = new RecordingAgent(Shift, Scene, _logger);

                Reader.ReaderFaulted += OnReaderFaulted;
                Recorder.RecordingFaulted += OnRecordingFaulted;

                await Reader.SetParametersAsync();
            }
            catch (Exception ex)
            {
                ErrorMessage = (ex is DeviceException devEx)
                    ? $"{ex.Message}\r\n{devEx.ErrorDetail}"
                    : $"System Error ({ex.GetType().Name})";

                _logger.LogError(LogPrefix + ErrorMessage);
                _logger.LogDebug(LogPrefix + ex);
            }
            finally
            {
                HardwareControlProgressChanged(_isHardwareFaulted ? HardwareControlProgress.Errored : HardwareControlProgress.Completed);
            }
        }

        public async Task ResumeHardwareControlAsync(bool restartReader)
        {
            if (_isHardwareFaulted)
            {
                return;
            }

            try
            {
                if (restartReader)
                {
                    HardwareControlProgressChanged(HardwareControlProgress.RestartingReader);
                    await Reader.PowerCycleAsync();
                }

                HardwareControlProgressChanged(HardwareControlProgress.Initialising);
                await Camera.InitialiseAsync();
                await Camera.StartAsync();

                if (Camera.Status == DeviceStatus.Unknown ||
                    Camera.Status == DeviceStatus.Disconnected)
                {
                    return;
                }

                await Recorder.InitialiseAsync();
                await Reader.InitialiseAsync();

                HardwareControlProgressChanged(HardwareControlProgress.Starting);
                await Recorder.StartAsync();
                await Reader.StartAsync();
            }
            catch (Exception ex)
            {
                ErrorMessage = (ex is DeviceException devEx)
                    ? $"{ex.Message}\r\n{devEx.ErrorDetail}"
                    : $"System Error ({ex.GetType().Name})";

                _logger.LogError(LogPrefix + ErrorMessage);
                _logger.LogDebug(LogPrefix + ex);
            }
            finally
            {
                HardwareControlProgressChanged(_isHardwareFaulted ? HardwareControlProgress.Errored : HardwareControlProgress.Completed);
            }
        }

        private async void OnRecordingFaulted(Exception? fault)
        {
            _logger.LogError(LogPrefix + $"Recorder encountered fault{(fault != null ? $": {fault.Message}" : string.Empty)}");

            HardwareControlProgressChanged(HardwareControlProgress.Errored);

            try
            {
                await Reader.StopAsync();

                if (fault is FFmpegNotFoundException)
                {
                    throw fault;
                }

                _logger.LogInformation(LogPrefix + "Attempting to recover recording");

                HardwareControlProgressChanged(HardwareControlProgress.Starting);

                Thread.Sleep(1000);

                await Reader.InitialiseAsync();
                await Recorder.InitialiseAsync();
                await Recorder.StartAsync();
                await Reader.StartAsync();

            }
            catch (Exception ex)
            {
                ErrorMessage = (ex is DeviceException devEx)
                    ? $"{ex.Message}\r\n{devEx.ErrorDetail}"
                    : $"System Error ({ex.GetType().Name})";

                _logger.LogError(LogPrefix + ErrorMessage);
                _logger.LogDebug(LogPrefix + ex);
            }
            finally
            {
                HardwareControlProgressChanged(_isHardwareFaulted ? HardwareControlProgress.Errored : HardwareControlProgress.Completed);
            }
        }

        private async void OnPreviewRefresh(object? sender, System.Timers.ElapsedEventArgs e)
        {
            try
            {
                await Camera.StopAsync();
                await Camera.StartAsync();
            }
            catch (Exception ex)
            {
                ErrorMessage = (ex is DeviceException devEx)
                    ? $"{ex.Message}\r\n{devEx.ErrorDetail}"
                    : $"System Error ({ex.GetType().Name})";

                _logger.LogError(LogPrefix + ErrorMessage);
                _logger.LogDebug(LogPrefix + ex);
            }
            finally
            {
                HardwareControlProgressChanged(_isHardwareFaulted ? HardwareControlProgress.Errored : HardwareControlProgress.Completed);
            }
        }

        private async void OnReaderFaulted(IRfidReader.ReaderErrorType errorType, string exception)
        {
            try
            {
                switch (errorType)
                {
                    case IRfidReader.ReaderErrorType.Fatal:
                    case IRfidReader.ReaderErrorType.Timeout:
                    case IRfidReader.ReaderErrorType.OpenConnectionError:
                        {
                            HardwareControlProgressChanged(HardwareControlProgress.RestartingReader);

                            await Reader.StopAsync();

                            _logger.LogInformation(LogPrefix + $"Will retry connection to sensor after {ReaderConnectionRetryIntervalSeconds}s");

                            await Task.Delay(ReaderConnectionRetryIntervalSeconds * 1000);

                            if (Camera.Status == DeviceStatus.Connected &&
                                Recorder.Status == DeviceStatus.Connected)
                            {
                                await Reader.InitialiseAsync();
                                await Reader.StartAsync();
                            }
                            else
                            {
                                _logger.LogInformation(LogPrefix + "Sensor restart aborted becuase system is disconnected");
                            }
                        }
                        break;
                    default:
                        {
                            throw new DeviceException($"Received an unhandled Sensor Fault", errorType.ToString());
                        }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = (ex is DeviceException devEx)
                    ? $"{ex.Message}\r\n{devEx.ErrorDetail}"
                    : $"System Error ({ex.GetType().Name})";

                _logger.LogError(LogPrefix + ErrorMessage);
                _logger.LogDebug(LogPrefix + ex);
            }
            finally
            {
                HardwareControlProgressChanged(_isHardwareFaulted ? HardwareControlProgress.Errored : HardwareControlProgress.Completed);
            }
        }
    }
}
