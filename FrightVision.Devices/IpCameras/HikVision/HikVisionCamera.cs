using FrightVision.Data;
using FrightVision.Data.Model;
using System.Text;

namespace FrightVision.Devices.IpCameras.HikVision
{
    public class HikVisionCamera : ICamera
    {
        private int _userID = -1;
        
        private uint _lastErr = 0;

        private int _realHandle = -1;

        private bool _initSDK = false;

        private CHCNetSDK.NET_DVR_DEVICEINFO_V30 _deviceInfo;

        public event Action<string>? CameraNotification;

        public CameraConfigurationEntity Configuration { get; set; }

        public HikVisionCamera(CameraConfigurationEntity configuration)
        {
            Configuration = configuration;
            _deviceInfo = new CHCNetSDK.NET_DVR_DEVICEINFO_V30();
        }

        public string SerialNumber => (_initSDK)
            ? Encoding.UTF8.GetString(_deviceInfo.sSerialNumber).TrimEnd('\0')
            : "Uninitialised";

        public void Initialise()
        {
            _initSDK = CHCNetSDK.NET_DVR_Init();
            if (_initSDK == false)
            {
                throw new DeviceException("Unknown Initialisation Error");
            }

            //Logout user first to avoid max connection error
            if (_userID >= 0)
            {
                CHCNetSDK.NET_DVR_Logout(_userID);
            }

            _userID = CHCNetSDK.NET_DVR_Login_V30(
                Configuration.IpAddress, 
                Configuration.MonitoringPort,
                Configuration.Username,
                Configuration.Password,
                ref _deviceInfo);

            if (_userID < 0)
            {
                _lastErr = CHCNetSDK.NET_DVR_GetLastError();

                throw new HikVisionDeviceException("NET_DVR_Login_V30 failed", _lastErr);
            }
        }

        public void StartPreview(IntPtr viewport)
        {
            if (_userID < 0)
            {
                throw new DeviceException("User Not logged in");
            }

            if (_realHandle < 0)
            {
                var previewInfo = new CHCNetSDK.NET_DVR_PREVIEWINFO()
                {
                    hPlayWnd = viewport,
                    lChannel = Configuration.Channel,
                    dwStreamType = 1,
                    dwLinkMode = 0,
                    bBlocked = true,
                    dwDisplayBufNum = 1,
                    byProtoType = 0,
                    byPreviewMode = 0,
                };

                IntPtr pUser = new IntPtr();
                _realHandle = CHCNetSDK.NET_DVR_RealPlay_V40(_userID, ref previewInfo, null/*RealData*/, pUser);
                if (_realHandle < 0)
                {
                    _lastErr = CHCNetSDK.NET_DVR_GetLastError();
                    throw new HikVisionDeviceException("NET_DVR_RealPlay_V40 failed", _lastErr);
                }
            }
        }

        public void StopPreview()
        {
            if (!CHCNetSDK.NET_DVR_StopRealPlay(_realHandle))
            {
                _lastErr = CHCNetSDK.NET_DVR_GetLastError();
                throw new HikVisionDeviceException("NET_DVR_StopRealPlay failed", _lastErr);
            }
            
            _realHandle = -1;
        }

        ~HikVisionCamera()
        {
            if (_realHandle >= 0)
            {
                CHCNetSDK.NET_DVR_StopRealPlay(_realHandle);
            }

            if (_userID >= 0)
            {
                CHCNetSDK.NET_DVR_Logout(_userID);
            }

            if (_initSDK == true)
            {
                CHCNetSDK.NET_DVR_Cleanup();
            }
        }
    }
}
