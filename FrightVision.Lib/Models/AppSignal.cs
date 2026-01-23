namespace FrightVision.Models
{
    [Flags]
    public enum AppSignal
    {
        Unknown = 0,
        Startup,
        UserShutdown,
        UnexpectedShutdown,
        Restart,
        Pause,
        ShutdownCompleted
    }
}
