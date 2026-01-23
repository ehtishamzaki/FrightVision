using FrightVision.Devices.RfidReaders.Dummy;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using Microsoft.VisualBasic.Logging;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace FrightVision.Devices.RfidReaders.Face
{
    internal class FaceAppReader : IRfidReader
    {
        #region Members

        private readonly string SceneIP;

        private readonly ILogger _logger;

        private FaceAppComms _comms;

        private System.Timers.Timer _updateTimer;

        private CancellationTokenSource _cancelSource;

        private Task _grpcStreamTask;

        public Dictionary<string, FaceTagDataRecord> _tagRegistry = [];

        private object _lockRegistry = new();

        #endregion

        #region Constants

        private const float ReceiveTimeout = 5f;

        private readonly float HeartbeatInterval = 0.5f;

        private const int TagStaleInterval = 5;

        private const int ReaderRestartCooldown = 9;

        private const int ReaderSampleFrequency = 10;

        private const int UpdateRegistryInterval = 250;

        #endregion

        #region Events

        public event Action<TagData>? TagDetected;

        public event Action<TagData>? TagUpdated;

        public event Action<TagData>? TagUndetected;

        public event Action<IRfidReader.ReaderErrorType, string>? ReaderFault;

        #endregion

        public FaceAppReader(IDeviceComms comms, 
            ILogger logger, 
            string sceneIP = "127.0.0.1")
        {
            _logger = logger;
            SceneIP = sceneIP;
            _comms = (FaceAppComms)comms;
            _cancelSource = new CancellationTokenSource();
            
            _updateTimer = new System.Timers.Timer(UpdateRegistryInterval);
            _updateTimer.Elapsed += UpdateTagRegistry;
        }

        public void Initialise()
        {
        }

        public void PowerCycle()
        {
            if (_comms?.IsConnected == false)
                StartListening();

            StopListening();
            Thread.Sleep(ReaderRestartCooldown * 1000);
        }

        public IReaderParameters GetParameters()
        {
            return new DummyReaderParameters();
        }
        public void SetParameters(IReaderParameters readerParameters)
        {
        }

        public void StartListening()
        {
            if (_comms.IsConnected)
                return;

            _cancelSource = new CancellationTokenSource();

            int retries = 3;
            var rand = new Random();

            do
            {
                try
                {
                    // multiple simultaneous reader connection attempts
                    Thread.Sleep(rand.Next(200, 1000));
                    _comms.Connect();
                    break;
                }
                catch
                {
                    retries--;
                }
            } 
            while (retries > 0);

            if (retries == 0)
                throw new DeviceException($"Failed to connect to sensor after 3 tries");
            // start the update event
            _updateTimer.Start();

            _grpcStreamTask = Task.Run(ListenGRpc, _cancelSource.Token)
                .ContinueWith((readLoop) =>
                {
                    if (!readLoop.IsCompletedSuccessfully)
                    {
                        // check the inner exception
                        if (readLoop.Exception != null && readLoop.Exception.InnerException != null &&
                            readLoop.Exception.InnerException is RpcException rpcEx)
                        {
                            ReaderFault?.Invoke(IRfidReader.ReaderErrorType.Fatal,
                                $"{nameof(FaceAppReader)} RpcException, {rpcEx.Status}");
                        }
                        else if (readLoop.Exception != null)
                        {
                            ReaderFault?.Invoke(IRfidReader.ReaderErrorType.Fatal,
                                readLoop.Exception != null ? readLoop.Exception.Message : $"{nameof(FaceAppReader)} socket receive failed");
                        }
                    }
                });

            // wait until the task starts
            _grpcStreamTask.Wait(1000);
        }

        public async void StopListening()
        {
            if (!_comms.IsConnected)
                return;

            _updateTimer.Stop();
            _cancelSource.Cancel();

            while (_grpcStreamTask.Status != TaskStatus.RanToCompletion ||
                   _grpcStreamTask.Status != TaskStatus.Faulted ||
                   _grpcStreamTask.Status != TaskStatus.Canceled)
                await Task.Delay(100);

            _comms.Close();
            _grpcStreamTask?.Dispose();
            _tagRegistry.Clear();
        }

        private void UpdateTagRegistry(object? sender, System.Timers.ElapsedEventArgs e)
        {
            try
            {
                lock (_lockRegistry)
                {
                    // get the stale tags
                    var staleTags = _tagRegistry
                        .Where(t => t.Value.Touched.AddSeconds(TagStaleInterval) < DateTime.Now)
                        .Select(tdr => tdr.Value.Tag);
                    // remove all the stale tags
                    foreach (var tag in staleTags)
                    {
                        TagUndetected?.Invoke(tag);
                        _tagRegistry.Remove(tag.GetTag().EPC, out _);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
            }
        }

        #region Comms

        private async Task ListenGRpc()
        {
            // loop while server is enumerating the event
            while (await _comms.Subscription.ResponseStream.MoveNext(_cancelSource.Token))
            {
                if (_cancelSource.IsCancellationRequested)
                    break;
                // the current event in the response
                var currentEvent = _comms.Subscription.ResponseStream.Current;
                if (currentEvent == null)
                    continue;

                var epc = currentEvent.PersonId;

                try
                {
                    
                    lock (_lockRegistry)
                    {
                        var isUri = Uri.IsWellFormedUriString(currentEvent.CameraUrl, UriKind.Absolute);
                        // create the face data tag
                        var tagData = new FaceTagData()
                        {
                            EPC = Encoding.Unicode.GetBytes(epc),
                            IPAddress = isUri ? new Uri(currentEvent.CameraUrl).Host : string.Empty,
                            Url = currentEvent.CameraUrl
                        };
                        // check if valid IP
                        _logger.LogDebug($"{nameof(ListenGRpc)}: SceneIP={SceneIP}, TagIP={tagData.IPAddress}, Tag={epc}");
#if !DEBUG
                    if (tagData.IPAddress != SceneIP.Trim())
                    {
                        _logger.LogDebug($"{nameof(ListenGRpc)}: SceneIP={SceneIP} doesn't match the TagIP={tagData.IPAddress}, skipping...");
                        continue;
                    }
#endif

                        // check if tag already exist
                        var keyFound = _tagRegistry.ContainsKey(epc);
                        if (keyFound)
                        {
                            // update the detection time for face tag
                            _tagRegistry[epc].Touched = DateTime.Now;
                            _tagRegistry[epc].Count++;

                            if (_tagRegistry[epc].Tag != tagData)
                            {
                                _tagRegistry[epc].Tag = tagData;
                                TagUpdated?.Invoke(tagData);
                            }
                        }
                        else
                        {
                            // add the tag to register
                            _tagRegistry.Add(epc, new FaceTagDataRecord(tagData)
                            {
                                Count = 0,
                                Touched = DateTime.Now
                            });
                            TagDetected?.Invoke(tagData);
                        }
                    }
                    
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "error in ListenGRpc");
                }
            }

        }

#endregion
    }
}
