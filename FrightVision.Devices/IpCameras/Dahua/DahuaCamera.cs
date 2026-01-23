using FrightVision.Data;
using FrightVision.Data.Model;
using NetSDKCS;

namespace FrightVision.Devices.IpCameras.Dahua
{
    public class DahuaCamera : ICamera
    {
        private IntPtr _loginID;

        private NET_DEVICEINFO_Ex _deviceInfo;
        private IntPtr _playID;

        public event Action<string>? CameraNotification;

        public CameraConfigurationEntity Configuration {get; set;}

        public string SerialNumber
        {
            get
            {
                return _deviceInfo.sSerialNumber;
            }
        }

        public DahuaCamera(CameraConfigurationEntity configuration)
        {
            Configuration = configuration;
        }

        public void Initialise()
        {
            NETClient.Init(OnCameraDisconnected, dwUser: IntPtr.Zero, stuInitParam: null);
            NETClient.SetAutoReconnect(OnCameraReconnect, dwUser: IntPtr.Zero);

            _loginID = NETClient.LoginWithHighLevelSecurity(
                Configuration.IpAddress, 
                Configuration.MonitoringPort, 
                Configuration.Username, 
                Configuration.Password,
                emSpecCap: EM_LOGIN_SPAC_CAP_TYPE.TCP, pCapParam: IntPtr.Zero, ref _deviceInfo);

            if (IntPtr.Zero == _loginID)
            {
                throw new DeviceException(NETClient.GetLastError());
            }
        }

        public void StartPreview(IntPtr viewport)
        {
            if (_playID == IntPtr.Zero)
            {
                //Use lower-resolution substream
                _playID = NETClient.RealPlay(_loginID, Configuration.Channel, viewport, EM_RealPlayType.Realplay_1);

                if (_playID == IntPtr.Zero)
                {
                    throw new DeviceException(NETClient.GetLastError());
                }
            }
        }

        public void StopPreview()
        {
            int retries = 3;
            var rand = new Random();

            do
            {
                Thread.Sleep(rand.Next(200, 600));

                if (NETClient.StopRealPlay(_playID))
                {
                    break;
                }
                else
                {
                    retries--;
                }
            } while (retries > 0);
            
            if (retries == 0)
            {
                throw new DeviceException("Couldn't Stop Preview after 3 tries");
            }

            retries = 3;

            do
            {
                Thread.Sleep(rand.Next(200, 600));

                if (NETClient.Logout(_loginID))
                {
                    break;
                }
                else
                {
                    retries--;
                }
            } while (retries > 0);

            if (retries == 0)
            {
                throw new DeviceException("Couldn't logout after 3 tries");
            }
        }

        private void OnCameraReconnect(IntPtr lLoginID, IntPtr pchDVRIP, int nDVRPort, IntPtr dwUser)
        {
            CameraNotification?.Invoke("Camera reconnected");
        }

        private void OnCameraDisconnected(IntPtr lLoginID, IntPtr pchDVRIP, int nDVRPort, IntPtr dwUser)
        {
            CameraNotification?.Invoke("Camera disconnected");
        }
    }
}
