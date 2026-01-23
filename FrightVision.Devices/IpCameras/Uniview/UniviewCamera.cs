using FrightVision.Data.Model;
using System.Runtime.InteropServices;
using System.Text;

namespace FrightVision.Devices.IpCameras.Uniview
{

    internal class UniviewCamera : ICamera
    {
        private NETDEV_DEVICE_LOGIN_INFO_S _deviceLoginInfo;
        private NETDEV_SELOG_INFO_S _logInfo;
        private int _initSDK;
        private IntPtr _userID;
        private int _lastErr;
        private IntPtr _playHandle;
        
        private string? _deviceName;

        public const int LoginPort = 80;

        public CameraConfigurationEntity Configuration { get; set; }

        public string SerialNumber => _deviceName ?? "Uninitialised";

        public event Action<string>? CameraNotification;

        public UniviewCamera(CameraConfigurationEntity configuration)
        {
            Configuration = configuration;
            
            _logInfo = new NETDEV_SELOG_INFO_S();
            _deviceLoginInfo = new NETDEV_DEVICE_LOGIN_INFO_S()
            {
                szIPAddr = Configuration.IpAddress,
                dwPort = LoginPort,
                szUserName = Configuration.Username,
                szPassword = Configuration.Password,
                dwLoginProto = (int)NETDEV_LOGIN_PROTO_E.NETDEV_LOGIN_PROTO_ONVIF
            };
        }

        public void Initialise()
        {
            //Logout user first to avoid max connection error
            if (_userID != IntPtr.Zero)
            {
                _ = NETDEVSDK.NETDEV_Logout(_userID);
                _initSDK = 0;
            }

            _initSDK = NETDEVSDK.NETDEV_Init();
            if (_initSDK != NETDEVSDK.TRUE)
            {
                throw new DeviceException("SDK Initialisation Error");
            }

            _userID = NETDEVSDK.NETDEV_Login_V30(ref _deviceLoginInfo, ref _logInfo);

            if (_userID == IntPtr.Zero)
            {
                _lastErr = NETDEVSDK.NETDEV_GetLastError();

                throw new DeviceException("NETDEV_Login_V30 failed, error code " + _lastErr);
            }

            _deviceName = GetDeviceName();
        }

        public void StartPreview(IntPtr viewport)
        {
            if (_userID == IntPtr.Zero)
            {
                throw new DeviceException("Can't start preview - user not logged in");
            }

            NETDEV_PREVIEWINFO_S previewInfo = new NETDEV_PREVIEWINFO_S()
            {
                dwChannelID = Configuration.Channel,
                dwLinkMode = (int)NETDEV_PROTOCAL_E.NETDEV_TRANSPROTOCAL_RTPTCP,
                dwStreamType = (int)NETDEV_LIVE_STREAM_INDEX_E.NETDEV_LIVE_STREAM_INDEX_AUX,
                hPlayWnd = viewport
            };

            _playHandle = NETDEVSDK.NETDEV_RealPlay(_userID, ref previewInfo, cbPlayDataCallBack: IntPtr.Zero, lpUserData: IntPtr.Zero);

            if (_playHandle == IntPtr.Zero)
            {
                _lastErr = NETDEVSDK.NETDEV_GetLastError();

                throw new DeviceException("Couldn't start Camera Preview - Last error code " + _lastErr);
            }
        }

        public void StopPreview()
        {
            var res = NETDEVSDK.NETDEV_StopRealPlay(_playHandle);

            if (res != NETDEVSDK.TRUE)
            {
                _lastErr = NETDEVSDK.NETDEV_GetLastError();

                throw new DeviceException("Couldn't stop Camera Preview - Last error code " + _lastErr);
            }
        }

        private string? GetDeviceName()
        {
            NETDEV_DEVICE_BASICINFO_S deviceInfo = new NETDEV_DEVICE_BASICINFO_S();
            int numBytes = 0;         
            
            var ret = NETDEVSDK.NETDEV_GetDevConfig(
                _userID, 
                Configuration.Channel, 
                (int)NETDEV_CONFIG_COMMAND_E.NETDEV_GET_DEVICECFG, 
                ref deviceInfo,
                Marshal.SizeOf(deviceInfo), ref numBytes);

            return (ret == NETDEVSDK.TRUE) 
                ? Encoding.UTF8.GetString(deviceInfo.szDeviceName).Split('\0').FirstOrDefault()
                : null;
        }
    }
}
