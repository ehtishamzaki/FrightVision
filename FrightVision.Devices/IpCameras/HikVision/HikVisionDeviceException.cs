namespace FrightVision.Devices.IpCameras.HikVision
{
    [Serializable]
    public class HikVisionDeviceException : DeviceException
    {
        public HikVisionDeviceException(string message, uint errorCode) : base(message)
        {
            ErrorDetail = errorCode switch
            {
                18 => "Parameter Error: Channel",
                153 => "Too Many Incorrect Login Attempts",
                _   => $"Unmapped code {errorCode}"
            };
        }
    }
}
