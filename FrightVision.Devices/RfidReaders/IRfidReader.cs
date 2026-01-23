using System.Security.Cryptography;

namespace FrightVision.Devices.RfidReaders
{
    public interface IRfidReader
    {
        public void Initialise();

        public void StartListening();

        public void StopListening();

        public void PowerCycle();

        public IReaderParameters GetParameters();

        public void SetParameters(IReaderParameters readerParameters);

        public event Action<TagData>? TagDetected;

        public event Action<TagData>? TagUpdated;

        public event Action<TagData>? TagUndetected;

        public event Action<ReaderErrorType, string>? ReaderFault;

        public enum ReaderParameterType
        {
            Unknown = 0,
            Address,
        }

        public enum ReaderErrorType
        {
            Unknown = 0,
            ParameterError,
            OpenConnectionError,
            CloseConnectionError,
            ReceiveError,
            SendError,
            Fatal,
            Timeout,
            Message
        }
    }
}
