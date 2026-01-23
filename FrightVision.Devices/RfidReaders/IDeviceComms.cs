namespace FrightVision.Devices.RfidReaders
{
    public interface IDeviceComms
    {
        public byte DeviceAddress { get; set; }

        public string Label { get; }

        public bool IsConnected { get; }

        public void Connect();

        public int ReceiveBytes(ref byte[] bytesRecv);

        public string ReceiveStr();

        public void Send(string CommandMessge);

        public void Flush();

        public void Close();
    }
}