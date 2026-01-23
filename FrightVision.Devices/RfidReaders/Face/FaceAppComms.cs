using Grpc.Core;
using Grpc.Net.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Videobooth.Facev2.Events;
using static Videobooth.Facev2.Services.PersonEventService;

namespace FrightVision.Devices.RfidReaders.Face
{
    internal class FaceAppComms : IDeviceComms
    {
        #region Members

        private CancellationTokenSource _cancel;
        private IPEndPoint _endpoint;
        private GrpcChannel _grpcChannel;
        private PersonEventServiceClient _personEventService;
        
        #endregion

        #region Properties

        public byte DeviceAddress { get; set; } = 0xFF;

        public bool IsConnected => _grpcChannel?.State == ConnectivityState.Ready;

        public string Label => _endpoint.Serialize().ToString();

        public AsyncServerStreamingCall<Event> Subscription { get; private set; }

        public Status SubscriptionStatus
        {
            get
            {
                return Subscription.GetStatus();
            }
        }

        #endregion

        public FaceAppComms(IPEndPoint endPoint)
        {
            _endpoint = endPoint;
        }

        public void Close()
        {
            Subscription?.Dispose();
            Subscription = null;

            _grpcChannel?.Dispose();
            _grpcChannel = null;
            _personEventService = null;
        }

        public void Connect()
        {
            _cancel = new CancellationTokenSource(5000);
            try
            {
                _grpcChannel = GrpcChannel.ForAddress($"http://{_endpoint}");
                _grpcChannel.ConnectAsync(_cancel.Token).Wait();
                _personEventService = new PersonEventServiceClient(_grpcChannel);
                Subscription = _personEventService.Subscribe(new());
            }
            catch
            {
                Close();
                throw;
            }
        }

        public void Flush()
        {
        }

        public int ReceiveBytes(ref byte[] bytesRecv)
            => 0;

        public string ReceiveStr() =>
            string.Empty;

        public void Send(string CommandMessge)
        {
        }

    }
}
