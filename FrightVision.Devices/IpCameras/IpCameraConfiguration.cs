namespace FrightVision.Devices.IpCameras
{
    public class IpCameraConfiguration
    {
        public IpCameraType CameraType { get; set; }

        public string IpAddress { get; set; } = string.Empty;

        public ushort RstpPort { get; set; }

        public ushort MonitoringPort { get; set; }

        public int Channel { get; set; }

        public string Username { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public enum IpCameraType
        {
            Unknown = 0,
            HikVision,
            Dahua
        }
    }
}
