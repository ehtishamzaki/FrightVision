using System.Text;
using System.Net;
using System.Net.Sockets;

namespace FrightVision.Devices.RfidReaders
{
    public class SocketDeviceComms : IDeviceComms
    {
        #region Members

        private IPEndPoint _endpoint;

        private Socket? _socket;

        private byte[] _recvBytes = new byte[4096];

        private int _bytesNum;

        #endregion

        #region Properties

        public byte DeviceAddress { get; set; } = 0xFF;

        public bool IsConnected => _socket?.Connected ?? false;

        public string Label => _endpoint.Serialize().ToString();

        #endregion

        public SocketDeviceComms(IPEndPoint ipEndPoint, byte deviceAddress)
        {
            DeviceAddress = deviceAddress;
            _endpoint = ipEndPoint;
            
        }

        public void Connect()
        {
            _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            _socket.Blocking = true;
            _socket.Connect(_endpoint);
        }

        public int ReceiveBytes(ref byte[] bytesRecv)
        {
            _bytesNum = _socket?.Receive(bytesRecv) ?? 0;

            return _bytesNum;
        }

        public string ReceiveStr()
        {
            string recvStr = "";

            _bytesNum = _socket?.Receive(_recvBytes, _recvBytes.Length, 0) ?? 0;

            recvStr += Encoding.ASCII.GetString(_recvBytes, 0, _bytesNum);

            return recvStr;
        }

        public void Send(string CommandMessge)
        {
            var byteArray = HexStringToBinary(CommandMessge);

            _socket?.SendAsync(byteArray, SocketFlags.None);
        }

        public void Close()
        {
            _socket?.Shutdown(SocketShutdown.Both);
            _socket?.Close(2);
            _socket = null;
        }

        private byte[] HexStringToBinary(string hexstring)
        {

            string[] tmpary = hexstring.Trim().Split(' ');
            byte[] buff = new byte[tmpary.Length];
            for (int i = 0; i < buff.Length; i++)
            {
                buff[i] = Convert.ToByte(tmpary[i], 16);
            }
            return buff;
        }

        public void Flush()
        {
            _socket?.Close();
            _socket?.Connect(_endpoint);
        }
    }
}
