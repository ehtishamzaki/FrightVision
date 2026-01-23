namespace FrightVision.Devices
{
    [Serializable]
    public class DeviceException : Exception
    {
        public string? ErrorDetail { get; protected set; }

        public DeviceException() { }

        public DeviceException(string message) : base(message) { }

        public DeviceException(string message, Exception? inner) : base(message, inner) { }

        public DeviceException(string message, string detail) : base(message)
        {
            ErrorDetail = detail;
        }

        protected DeviceException(
          System.Runtime.Serialization.SerializationInfo info,
          System.Runtime.Serialization.StreamingContext context) : base(info, context) { }
    }
}