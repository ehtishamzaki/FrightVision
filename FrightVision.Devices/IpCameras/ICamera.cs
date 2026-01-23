using FrightVision.Data;
using FrightVision.Data.Model;

namespace FrightVision.Devices.IpCameras
{
    public interface ICamera
    {
        CameraConfigurationEntity Configuration { get; set; }

        public string SerialNumber { get; }

        void Initialise();

        void StartPreview(IntPtr viewport);

        void StopPreview();

        public event Action<string>? CameraNotification;
    }
}
