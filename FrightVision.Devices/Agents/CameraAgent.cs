using FrightVision.Data;
using FrightVision.Data.Model;
using FrightVision.Devices.IpCameras;
using FrightVision.Models;
using Microsoft.Extensions.Logging;
using System.Drawing.Text;

namespace FrightVision.Agents
{
    public class CameraAgent : AgentBase
    {
        private ICamera? _camera;

        private IntPtr _vpHandle;

        private const int InitialisationRetries = 5;

        public IntPtr Viewport
        {
            get { return _vpHandle; }
            set { _vpHandle = value; }
        }

        public CameraConfigurationEntity Configuration
        {
            get { return _scene.CameraConfig; }
            set
            {
                _scene.CameraConfig = value;
            }
        }

        public CameraAgent(SceneEntity scene, ILogger logger) : base(scene, logger)
        {
            //Validate Camera Config

            try
            {
                switch (Configuration.CameraType)
                {
                    case IpCameraType.HikVision:
                        _camera = new Devices.IpCameras.HikVision.HikVisionCamera(Configuration);
                        break;
                    case IpCameraType.Dahua:
                        _camera = new Devices.IpCameras.Dahua.DahuaCamera(Configuration);
                        break;
                    case IpCameraType.Dummy:
                        _camera = new Devices.IpCameras.Dummy.DummyCamera(Configuration);
                        break;
                    case IpCameraType.Uniview:
                        _camera = new Devices.IpCameras.Uniview.UniviewCamera(Configuration);
                        break;
                    case IpCameraType.Unknown:
                    default:
                        {
                            throw new ArgumentException($"Unknown configuration type");
                        }
                }

                _camera.CameraNotification += OnCameraNotification;

                var camIdentifier = $"{_camera.GetType().Name }'@{_camera.Configuration.IpAddress}";
                LogInfo($"Configured camera '{camIdentifier}");
                LogPrefix += $"[{camIdentifier}] ";
            }
            catch (Exception ex)
            {
                LogError($"Couldn't create IP Camera: {ex.Message}");
            }
        }

        public override async Task StartAsync()
        {
            if (_camera is null)
            {
                LogInfo($"{nameof(StartAsync)} called on uninitialised camera");

                return;
            }

            if (Status != DeviceStatus.Standby)
            {
                LogWarning($"Start called on camera in the '{Status}' state");

                return;
            }

            await ExecuteAsync(() => { _camera?.StartPreview(_vpHandle); });

            Status = DeviceStatus.Connected;
        }

        public override async Task StopAsync()
        {
            if (_camera is null)
            {
                LogInfo($"{nameof(StopAsync)} called on uninitialised camera");

                return;
            }

            if (Status != DeviceStatus.Connected)
            {
                LogWarning($"Stop called on camera in the '{Status}' state");

                Status = DeviceStatus.Disconnected;

                return;
            }

            await ExecuteAsync(() => _camera?.StopPreview());

            Status = DeviceStatus.Disconnected;

            if (Control.FromHandle(_vpHandle) is PictureBox pb)
            {
                pb.Refresh();
            }
            else
            {
                Status = DeviceStatus.Error;

                throw new Devices.DeviceException("Could not shutdown Camera viewport");
            }
        }

        public override async Task InitialiseAsync()
        {
            if (_camera is null)
            {
                LogInfo($"{nameof(InitialiseAsync)} called on uninitialised camera");

                return;
            }

            if (Status == DeviceStatus.Connected || Status == DeviceStatus.Standby)
            {
                LogWarning($"Initialise called on camera in the '{Status}' state");

                return;
            }

            await ExecuteAsync(() =>
            {
                int retries = InitialisationRetries - 1;

                do
                {
                    try
                    {
                        _camera?.Initialise();

                        retries = int.MinValue;
                    }
                    catch (Devices.DeviceException ex)
                    {
                        if (retries == 0)
                        {
                            throw ex;
                        }
                        else
                        {
                            LogWarning($"Initialisation failed, {retries} attempt(s) remaining..");
                            Task.Delay(3000);
                            retries--;
                        }
                    }
                }
                while (retries >= 0);

            });

            LogInfo($"Camera Initialised with s/n: '{_camera?.SerialNumber ?? "none"}'");

            Status = DeviceStatus.Standby;
        }

        private void OnCameraNotification(string message)
        {
            //Is there more fault-handling that can be done here?
            LogInfo(message);
        }
    }
}
