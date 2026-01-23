namespace FrightVision.Models
{
    [Flags]
    public enum DeviceStatus
    {
        Unknown = 0,
        Disconnected = 0x1,
        Standby = 0x2,
        Connected = 0x4,
        Error = 0x8
    }
}