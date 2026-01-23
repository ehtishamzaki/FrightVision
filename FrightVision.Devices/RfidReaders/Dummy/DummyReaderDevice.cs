using static FrightVision.Devices.RfidReaders.IRfidReader;

namespace FrightVision.Devices.RfidReaders.Dummy
{
    public class DummyReaderDevice : IRfidReader
    {
        public event Action<TagData>? TagDetected;

        public event Action<TagData>? TagUpdated;

        public event Action<TagData>? TagUndetected;

        private readonly List<DummyTagData> tags = new List<DummyTagData>
            {
                new DummyTagData { EPC = new byte[] { 0x01, 0x01 } },
                new DummyTagData { EPC = new byte[] { 0x02, 0x02 } },
                new DummyTagData { EPC = new byte[] { 0x03, 0x03 } },
                new DummyTagData { EPC = new byte[] { 0x04, 0x04 } },
                new DummyTagData { EPC = new byte[] { 0x05, 0x05 } },
                new DummyTagData { EPC = new byte[] { 0x06, 0x06 } },
                new DummyTagData { EPC = new byte[] { 0x07, 0x07 } },
                new DummyTagData { EPC = new byte[] { 0x08, 0x08 } },
                new DummyTagData { EPC = new byte[] { 0x09, 0x09 } },
                new DummyTagData { EPC = new byte[] { 0x0A, 0x0A } }
        };

        private List<Task> tasks = new();

        private CancellationTokenSource _cancelSource;

        private Random rand = new Random();

        public event Action<ReaderErrorType, string>? ReaderFault;

        public DummyReaderDevice()
        {
            _cancelSource = new CancellationTokenSource();
        }

        public void Initialise()
        {

        }

        public async void StartListening()
        {
            if (_cancelSource.IsCancellationRequested && !_cancelSource.TryReset())
                _cancelSource = new();

            await Task.Run(async () =>
            {
                foreach (var tag in tags)
                {
                    tasks.Add(Task.Run(async () =>
                    {
                        while (!_cancelSource.Token.IsCancellationRequested)
                        {
                            tag.SignalStrength = rand.Next(900, 1000) / 10;
                            TagDetected?.Invoke(tag);

                            await Task.Delay(rand.Next(5000, 12000));

                            tag.SignalStrength = rand.Next(100, 300) / 10;
                            TagUpdated?.Invoke(tag);

                            await Task.Delay(rand.Next(5000, 12000));

                            tag.SignalStrength = rand.Next(900, 1000) / 10;
                            TagUpdated?.Invoke(tag);

                            await Task.Delay(rand.Next(5000, 12000));

                            TagUndetected?.Invoke(tag);

                            await Task.Delay(rand.Next(5000, 12000));
                        }
                    }));

                    await Task.Delay(5000);
                }
            });
        }

        public void StopListening()
        {
            _cancelSource.Cancel();
            tasks.Clear();
        }

        public void PowerCycle()
        {
            _cancelSource.Cancel();
            tasks.Clear();
            
            Thread.Sleep(8000);
        }

        public void Dispose()
        {
        }

        public IReaderParameters GetParameters()
        {
            return new DummyReaderParameters();
        }

        public void SetParameters(IReaderParameters readerParameters)
        {
            
        }
    }
}
