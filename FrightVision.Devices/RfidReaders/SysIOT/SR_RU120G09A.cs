using System.Net.Sockets;
using System.Reflection;
using System.Text;

namespace FrightVision.Devices.RfidReaders.SysIOT
{
    public class SR_RU120G09A : IRfidReader
    {
        #region Members

        private IDeviceComms _comms;

        private System.Timers.Timer _updateTimer;

        private CancellationTokenSource _cancelSource;

        private Dictionary<byte[], TagDataRecord> _tagRegistry;

        private long _watchdog = 0;

        private List<Task> _readerLoopTasks = new List<Task>();

        private object _registryLock = new object();

        private readonly ManualResetEvent _stopReaderSignal = new(false);

        private readonly AutoResetEvent _parameterResponseAvaiableSignal = new AutoResetEvent(false);

        private readonly AutoResetEvent _parameterSetSignal = new AutoResetEvent(false);

        private readonly Queue<byte> _queue;

        private readonly Stack<ReaderResponseFrame> _latestParameterResponse = new Stack<ReaderResponseFrame>(1);

        #endregion

        #region Constants

        private const int ParameterResponseTimeout = 3;

        private const float ReceiveTimeout = 5f;

        private readonly float HeartbeatInterval = 0.5f;

        private const int TagStaleInterval = 5;

        private const int ReaderRestartCooldown = 9;

        private const int ReaderSampleFrequency = 10;

        private const int QMax = 8;

        private const int InventoryMax = 2;

        #endregion

        #region Events

        public event Action<TagData>? TagDetected;

        public event Action<TagData>? TagUpdated;

        public event Action<TagData>? TagUndetected;

        public event Action<IRfidReader.ReaderErrorType, string>? ReaderFault;

        private event Action<string[]> PacketReceived;

#if DEBUG
        public event Action<string>? DebugMessage;
#endif

        #endregion

        #region Properties

        private byte _qValue;

        public int QValue
        {
            get { return _qValue; }
            set
            {
                _qValue = (byte)(value < 0 ? 0 : value > QMax ? QMax : value);
            }
        }

        private byte _inventoryAlgo;

        public int InventoryAlgorithm
        {
            get { return _inventoryAlgo; }
            set
            {
               _inventoryAlgo = (byte)(value < 0 ? 0 : value > InventoryMax ? InventoryMax : value);
            }
        }

        #endregion

        public SR_RU120G09A(IDeviceComms comms)
        {
            _comms = comms;
            _cancelSource = new CancellationTokenSource();
            _queue = new Queue<byte>(0xFFFF);
            _tagRegistry = new Dictionary<byte[], TagDataRecord>(new Utils.EpcComparer());

            _updateTimer = new System.Timers.Timer(1000 / ReaderSampleFrequency);
            _updateTimer.Elapsed += UpdateTagRegistry;
            _updateTimer.AutoReset = true;

            PacketReceived += OnPacketReceived;
        }

        #region Device Control

        public void Initialise()
        {
            PowerCycle();
        }

        public void StartListening()
        {
            if (_comms.IsConnected)
            {
                return;
            }

            _cancelSource = new CancellationTokenSource();

            int retries = 3;
            var rand = new Random();

            do
            {
                try
                {
                    //Offset multiple simultaneous reader connection attempts
                    Thread.Sleep(rand.Next(200, 1000));
                    _comms.Connect();
                    break;
                }
                catch
                {
                    retries--;
                }
            } while (retries > 0);

            if (retries == 0)
            {
                throw new DeviceException($"Failed to connect to sensor after 3 tries");
            }

            _readerLoopTasks = new List<Task>
            {
                Task.Run(ReadBytesLoop, _cancelSource.Token).ContinueWith((readLoop) =>
                {
                    if (!readLoop.IsCompletedSuccessfully)
                    {
                        ReaderFault?.Invoke(IRfidReader.ReaderErrorType.Fatal,
                        readLoop.Exception != null ? readLoop.Exception.Message : $"{nameof(SR_RU120G09A)} socket receive failed");
                    }
                }),

                Task.Run(ParseFrameLoop, _cancelSource.Token).ContinueWith((parseLoop) =>
                {
                    if (!parseLoop.IsCompletedSuccessfully)
                    {
                        ReaderFault?.Invoke(IRfidReader.ReaderErrorType.Fatal,
                        parseLoop.Exception != null ? parseLoop.Exception.Message : $"{nameof(SR_RU120G09A)} frame parse failed");
                    }
                })
            };

#if DEBUG
            DebugMessage?.Invoke($"\tListening!");
#endif
        }

        public void StopListening()
        {
            if (_comms.IsConnected == false)
            {
                return;
            }

            _stopReaderSignal.Reset();
            _updateTimer.Stop();

            _cancelSource.Cancel();
            _comms.Close();

            try
            {
                Task.WaitAll(_readerLoopTasks.ToArray(),TimeSpan.FromSeconds(10));

#if DEBUG
                DebugMessage?.Invoke($"\tStopped Listening");
#endif
            }
            catch (OperationCanceledException)
            {
                ReaderFault?.Invoke(IRfidReader.ReaderErrorType.CloseConnectionError, "Close sensor queues timed out");
            }

            _readerLoopTasks?.Clear();
            _tagRegistry.Clear();
        }

        public void StartRead()
        {
            try
            {
                var cmd = Utilities.RFID_Q_ReadMulti(_comms.DeviceAddress, _inventoryAlgo, _qValue, loopNum: 0);

#if DEBUG
                DebugMessage?.Invoke($"\t-> StartRead {cmd}");
#endif

                _comms.Send(cmd);

                _updateTimer.Start();
            }
            catch (Exception ex)
            {
                ReaderFault?.Invoke(IRfidReader.ReaderErrorType.SendError, ex.Message);
            }
        }

        public void StopRead()
        {
            var cmd = Utilities.RFID_Q_StopRead(_comms.DeviceAddress);

#if DEBUG
            DebugMessage?.Invoke($"\t-> StopRead {cmd}");
#endif

            _comms.Send(cmd);

            if (!_stopReaderSignal.WaitOne(TimeSpan.FromSeconds(5)))
            {
                ReaderFault?.Invoke(IRfidReader.ReaderErrorType.ReceiveError, "Stop sensor command timed out");
            }
            else
            {
                _updateTimer.Stop();
            }
        }

        public IReaderParameters GetParameters()
        {
            if (_comms.IsConnected == false)
            {
                ReaderFault?.Invoke(IRfidReader.ReaderErrorType.OpenConnectionError, "GetParameters called while disconnected");

                throw new DeviceException("GetParameters called while disconnected");
            }

            SysIotReaderParameters outputParams = new SysIotReaderParameters();

            var properties = typeof(SysIotReaderParameters)
                .GetProperties()
                .Select(p => (p, Attribute.GetCustomAttribute(p, typeof(SysIotParameterGetAttribute)) as SysIotParameterGetAttribute))
                .Where(t => t.Item2 != null)
                .Cast<(PropertyInfo, SysIotParameterGetAttribute)>();

            bool alreadyConnected = _comms.IsConnected;

            int retries = 10;

            do
            {
                try
                {
                    foreach (var (prop, attribute) in properties)
                    {
                        try
                        {
                            var rawValue = GetParameter(attribute!);

                            if (rawValue.Length == 0)
                            {
                                continue;
                            }

                            if (prop.PropertyType == typeof(bool?))
                            {
                                prop.SetValue(outputParams, rawValue[0] != 0x00);
                            }
                            else if (prop.PropertyType == typeof(string))
                            {
                                prop.SetValue(outputParams, Encoding.ASCII.GetString(rawValue));
                            }
                            else if (prop.PropertyType == typeof(ushort?))
                            {
                                prop.SetValue(outputParams, BitConverter.ToUInt16(rawValue));
                            }
                            else if (prop.PropertyType == typeof(int?))
                            {
                                if (rawValue.Length < 4)
                                {
                                    //Pad right for BitConverter
                                    byte[] temp = new byte[4];
                                    rawValue.CopyTo(temp, 0);
                                    rawValue = temp;
                                }

                                prop.SetValue(outputParams, BitConverter.ToInt32(rawValue));
                            }
                            else
                            {
                                throw new FormatException($"Property {prop.Name} has invalid out type '{prop.PropertyType.Name}'");
                            }
                        }
                        catch (Exception ex)
                        {
                            ex.Data.Add(typeof(PropertyInfo), prop);
                            ex.Data.Add(typeof(SysIotParameterGetAttribute), attribute);
                            
                            throw;
                        }
                    }

                    retries = -1;
                }
                catch (Exception ex)
                {
                    var prop = ex.Data[typeof(PropertyInfo)] as PropertyInfo;
                    var attribute = ex.Data[typeof(SysIotParameterGetAttribute)] as SysIotParameterGetAttribute;

                    if (retries == 0)
                    {
                        string msg = (ex is TimeoutException)
                            ? $"Unable to get sensor parameter '{prop?.Name}' (key: 0x{attribute?.UpperCommandByte:X2}) after {ParameterResponseTimeout}s"
                            : ex.Message;

                        ReaderFault?.Invoke(IRfidReader.ReaderErrorType.ParameterError, msg);

                        throw new DeviceException(msg);
                    }
                    else
                    {
                        ReaderFault?.Invoke(IRfidReader.ReaderErrorType.ReceiveError, 
                            $"Failed to get parameter {prop?.Name}, retrying..");

                        //Thread.Sleep(500);

                        retries--;
                    }
                }
            }
            while (retries >= 0);

            if (alreadyConnected == false)
            {
                StopListening();
            }

            return outputParams;
        }

        private byte[] GetParameter(SysIotParameterGetAttribute parameterKey)
        {            
            //Length:1 + Cmd:2 + Status:1 + Data:N + CRC:2
            int headerLength = 6; 

            switch (parameterKey.UpperCommandByte)
            {
                case PacketDefinitions.MISC_CONFIG:
                case PacketDefinitions.CMD_GET_POWER:
                case PacketDefinitions.CMD_GET_MODULE_INFO:
                    break;
                default:
                    throw new NotImplementedException($"Command {parameterKey.UpperCommandByte:X2} " +
                                                      $"not implemented for {nameof(GetParameter)}");
            }

            string cmd = Utilities.SysIot_BuildFrameString(
                                        _comms.DeviceAddress,
                                        parameterKey.UpperCommandByte,
                                        parameterKey.LowerCommandByte,
                                        parameterKey.CommandParameters);

#if DEBUG
            DebugMessage?.Invoke($"\t-> {cmd}");
#endif

            _comms.Send(cmd);

            if (_parameterResponseAvaiableSignal.WaitOne(TimeSpan.FromSeconds(ParameterResponseTimeout)) == false)
            {
                throw new TimeoutException(parameterKey.UpperCommandByte.ToString());
            }

            var response = _latestParameterResponse.Pop();

            var trimmedResponse = response.Parameters
                .Take(response.Length - headerLength)
                .Reverse() // Device is little-endian
                .ToArray();

            return trimmedResponse;
        }

        public void SetParameters(IReaderParameters parameters)
        {
            if (_comms.IsConnected == false)
            {
                ReaderFault?.Invoke(IRfidReader.ReaderErrorType.OpenConnectionError, "SetParameters called while disconnected");

                throw new DeviceException("SetParameters called while disconnected");
            }

            if (parameters is not SysIotReaderParameters sysiotParams)
            {
                throw new ArgumentException($"{nameof(SetParameters)} requires argument of type {nameof(SysIotReaderParameters)}," +
                    $"got {parameters.GetType().Name}");
            }

            var properties = typeof(SysIotReaderParameters)
                .GetProperties()
                .Select(p => (p, Attribute.GetCustomAttribute(p, typeof(SysIotParameterSetAttribute)) as SysIotParameterSetAttribute))
                .Where(t => t.Item2 != null)
                .Cast<(PropertyInfo, SysIotParameterSetAttribute)>();

            foreach (var (prop, attribute) in properties)
            {
                try
                {
                    dynamic? val = prop.GetValue(sysiotParams);

                    if (val == null)
                    {
                        continue;
                    }

                    byte[] valueBytes = BitConverter.GetBytes(val);

                    SetParameter(attribute, valueBytes.Reverse().ToArray());

                }
                catch (Exception ex)
                {
                    string msg = (ex is TimeoutException)
                        ? $"Unable to set sensor parameter '{prop.Name}' (key: 0x{attribute.UpperCommandByte:X2}) after {ParameterResponseTimeout}s"
                        : ex.Message;

                    ReaderFault?.Invoke(IRfidReader.ReaderErrorType.ParameterError, msg);

                    throw new DeviceException(msg);
                }
            }
        }

        private void SetParameter(SysIotParameterSetAttribute key, byte[] arg)
        {
            string cmd = Utilities.SysIot_BuildFrameString(
                             _comms.DeviceAddress,
                             key.UpperCommandByte,
                             key.LowerCommandByte,
                             key.CommandParameters.Concat(arg).ToArray());

#if DEBUG
            DebugMessage?.Invoke($"\t-> {cmd}");
#endif

            _comms.Send(cmd);

            if (_parameterSetSignal.WaitOne(TimeSpan.FromSeconds(ParameterResponseTimeout)) == false)
            {
                throw new TimeoutException();
            }
        }

        public void PowerCycle()
        {
            bool alreadyConnected = _comms.IsConnected;

            if (alreadyConnected == false)
            {
                StartListening();
            }

            var cmd = Utilities.RFID_Q_Reset(_comms.DeviceAddress);

            _comms.Send(cmd);

#if DEBUG
            DebugMessage?.Invoke($"\t-> {cmd}");
#endif

            StopListening();

            Thread.Sleep(ReaderRestartCooldown * 1000);
        }

        #endregion

        #region Internal Tag Registry

        private void RegisterTag(SysIotTagData tagData)
        {
            var epc = tagData.EPC;

            if (epc == null)
            {
                ReaderFault?.Invoke(IRfidReader.ReaderErrorType.ReceiveError,
                    "Detected a tag with no EPC");

                return;
            }
            
            lock (_registryLock)
            {
                var keyFound = _tagRegistry.ContainsKey(epc);

                if (keyFound)
                {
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
                    _tagRegistry.Add(epc, new TagDataRecord(tagData)
                    {
                        Count = 0,
                        Touched = DateTime.Now
                    });

                    TagDetected?.Invoke(tagData);
                }
            }
        }

        private void UpdateTagRegistry(object? sender, System.Timers.ElapsedEventArgs e)
        {
            _watchdog++;

            if (_watchdog == ReceiveTimeout * ReaderSampleFrequency)
            {
                ReaderFault?.Invoke(IRfidReader.ReaderErrorType.Timeout, $"Didn't receive a packet response for {ReceiveTimeout} seconds");

                _updateTimer.Stop();

                StartRead();
            }

            lock (_registryLock)
            {
                //todo: Configure this 'stale' interval
                var staleTags = _tagRegistry.Where(t => t.Value.Touched.AddSeconds(TagStaleInterval) < DateTime.Now).Select(tdr => tdr.Value.Tag);

                foreach (var tag in staleTags)
                {
                    TagUndetected?.Invoke(tag);

                    _tagRegistry.Remove(tag.EPC, out _);
                }
            }
        }

        #endregion

        #region Comms

        private void ReadBytesLoop()
        {
            var byteArray = new byte[0x1FFFF];
            int recvCount = 0;

            _queue.Clear();

            while (!_cancelSource.Token.IsCancellationRequested)
            {
                try
                {
                    recvCount = _comms.ReceiveBytes(ref byteArray);
                }
                catch (SocketException ex)
                {
                   if (ex.SocketErrorCode != SocketError.ConnectionAborted)
                    {
                        throw;
                    }
                }

                if (recvCount == 0)
                    continue;

                lock (_queue)
                {
                    for (int i = 0; i < recvCount; i++)
                    {
                        _queue.Enqueue(byteArray[i]);

                        byteArray[i] = 0x00;
                    }   
                }
            }
        }

        private void ParseFrameLoop()
        {
            var buffer = new byte[4096];
            uint queueSize;

            while (!_cancelSource.Token.IsCancellationRequested)
            {
                queueSize = (uint)_queue.Count;

                if (queueSize == 0)
                {
                    continue;
                }
                    

                lock (_queue)
                {
                    for (int i = 0; i < queueSize; i++)
                    {
                        var dq = _queue.TryDequeue(out buffer[i]);

                        if (!dq)
                        {
                            ReaderFault?.Invoke(IRfidReader.ReaderErrorType.ReceiveError, $"Queue is empty, i={i} size={queueSize}");

                            break;
                        }

                        var format = Utilities.ReaderRespFrameParser(_comms.DeviceAddress, buffer[i]);

                        if (format == 0x00)
                        {
                            var frame = Utilities.ReaderRespFramePacket.ToBytes();
                            int responseLength = frame[3] + 3;
                            var packetData = new string[responseLength + 1L];

                            for (int j = 0; j < responseLength; j++)
                            {
                                packetData[j] = frame[j].ToString("X2");
                            }

                            queueSize = 0;

                            PacketReceived.Invoke(packetData);
                        }
                    }
                }
            }
        }

        private void OnPacketReceived(string[] packet)
        {
            _watchdog = 0;

            var serialisedPacket = string.Empty;
            for (int i = 0; i < packet.Length; i++)
            {
                serialisedPacket += packet[i] + " ";
            }

            var packetBytes = Utilities.GetHexBytes(serialisedPacket, out _);
            var structuredFrame = Utilities.GetReaderResponsFrameStructFromHexBuffer(packetBytes);

#if DEBUG
            DebugMessage?.Invoke("\t<- " + BitConverter.ToString(packetBytes));
#endif

            if (structuredFrame.Status == PacketDefinitions.FAIL_OK)
            {
                bool valid = false;
                var tagData = new SysIotTagData();

                switch (structuredFrame.CmdH)
                {
                    case PacketDefinitions.CMD_INVENTORY:
                    case PacketDefinitions.CMD_MULTI_ID:
                        {
                            valid = BuildTagFromFrame(structuredFrame, out tagData);

                            if (valid)
                            {
                                RegisterTag(tagData);
                            }
                            else
                            {
                                ReaderFault?.Invoke(IRfidReader.ReaderErrorType.ReceiveError, 
                                    $"Received an invalid '{structuredFrame.CmdH:X2}' packet");
                            }
                            break;
                        }

                    case PacketDefinitions.CMD_STOP_MULTI:
                    case PacketDefinitions.CMD_TEST_RESET:
                        {
                            _stopReaderSignal.Set();
                            break;
                        }
                    case PacketDefinitions.MISC_CONFIG:
                        {
                            if (structuredFrame.CmdL == PacketDefinitions.READER_OPERATION_GET)
                            {
                                _latestParameterResponse.Push(structuredFrame);
                                _parameterResponseAvaiableSignal.Set();
                            }
                            else
                            {
                                _parameterSetSignal.Set();
                            }

                            break;
                        }
                    case PacketDefinitions.CMD_GET_POWER:
                    case PacketDefinitions.CMD_GET_MODULE_INFO:
                        {
                            _latestParameterResponse.Push(structuredFrame);
                            _parameterResponseAvaiableSignal.Set();
                            break;
                        }
                    case PacketDefinitions.CMD_SET_POWER:
                        {
                            _parameterSetSignal.Set();
                            break;
                        }
                    case PacketDefinitions.CMD_EXE_FAILED:
                    default:
                        {
                            ReaderFault?.Invoke(IRfidReader.ReaderErrorType.ReceiveError,
                                $"Received an '{PacketDefinitions.CMD_EXE_FAILED}' packet");
                            break;
                        }
                }
            }
            else
            {
                if (structuredFrame.Status == PacketDefinitions.FAIL_INVENTORY_TAG_TIMEOUT)
                {
                    return;
                }

                ReaderFault?.Invoke(IRfidReader.ReaderErrorType.ReceiveError,
                    $"Received packet with status {structuredFrame.Status:X2}: {ParsePacketStatus(structuredFrame.Status)}");
            }   
        }

        private string ParsePacketStatus(byte status)
        {
            //TODO: Factor packet definitions into enums
            return status.ToString("X2") switch
            {
                PacketDefinitions.FAIL_INVALID_PARA => "FAIL_INVALID_PARA",
                PacketDefinitions.FAIL_INVENTORY_TAG_TIMEOUT_STR => "FAIL_INVENTORY_TAG_TIMEOUT",
                PacketDefinitions.FAIL_INVALID_CMD => "FAIL_INVALID_CMD",
                PacketDefinitions.FAIL_FHSS_FAIL => "FAIL_FHSS_FAIL",
                PacketDefinitions.FAIL_ANT_NOT_AVAILABLE => "FAIL_ANT_NOT_AVAILABLE",
                PacketDefinitions.FAIL_ACCESS_PWD_ERROR => "FAIL_ACCESS_PWD_ERROR",
                PacketDefinitions.FAIL_READ_MEMORY_NO_TAG => "FAIL_READ_MEMORY_NO_TAG",
                PacketDefinitions.FAIL_READ_ERROR_CODE_BASE => "FAIL_READ_ERROR_CODE_BASE",
                PacketDefinitions.FAIL_WRITE_MEMORY_NO_TAG => "FAIL_WRITE_MEMORY_NO_TAG",
                PacketDefinitions.FAIL_WRITE_ERROR_CODE_BASE => "FAIL_WRITE_ERROR_CODE_BASE",
                PacketDefinitions.FAIL_LOCK_NO_TAG => "FAIL_LOCK_NO_TAG",
                PacketDefinitions.FAIL_LOCK_ERROR_CODE_BASE => "FAIL_LOCK_ERROR_CODE_BASE",
                PacketDefinitions.FAIL_KILL_NO_TAG => "FAIL_KILL_NO_TAG",
                PacketDefinitions.FAIL_KILL_ERROR_CODE_BASE => "FAIL_KILL_ERROR_CODE_BASE",
                PacketDefinitions.FAIL_NXP_CHANGE_CONFIG_NO_TAG => "FAIL_NXP_CHANGE_CONFIG_NO_TAG",
                PacketDefinitions.FAIL_NXP_READPROTECT_NO_TAG => "FAIL_NXP_READPROTECT_NO_TAG",
                PacketDefinitions.FAIL_NXP_RESET_READPROTECT_NO_TAG => "FAIL_NXP_RESET_READPROTECT_NO_TAG",
                PacketDefinitions.FAIL_NXP_CHANGE_EAS_NO_TAG => "FAIL_NXP_CHANGE_EAS_NO_TAG",
                PacketDefinitions.FAIL_NXP_CHANGE_EAS_NOT_SECURE => "FAIL_NXP_CHANGE_EAS_NOT_SECURE",
                PacketDefinitions.FAIL_NXP_EAS_ALARM_NO_TAG => "FAIL_NXP_EAS_ALARM_NO_TAG",
                PacketDefinitions.FAIL_IPJ_MONZA_QT_NO_TAG => "FAIL_IPJ_MONZA_QT_NO_TAG",
                PacketDefinitions.FAIL_CUSTOM_CMD_BASE => "FAIL_CUSTOM_CMD_BASE",
                PacketDefinitions.FAIL_SUBCMD_UNDEF => "FAIL_SUBCMD_UNDEF",
                PacketDefinitions.FAIL_MAINCMD_UNDEF => "FAIL_MAINCMD_UNDEF",
                PacketDefinitions.FAIL_COMMAND_CRC => "FAIL_COMMAND_CRC",
                PacketDefinitions.FAIL_SYS_BUSYING => "FAIL_SYS_BUSYING",
                PacketDefinitions.FAIL_PARAMETER_FAIL => "FAIL_PARAMETER_FAIL",
                PacketDefinitions.FAIL_READER_FAIL => "FAIL_READER_FAIL",
                PacketDefinitions.FAIL_TAG_FAIL => "FAIL_TAG_FAIL",
                _ => $"Undefined {status:X2}",
            };
        }

        private bool BuildTagFromFrame(ReaderResponseFrame frame, out SysIotTagData tag)
        {
            tag = new SysIotTagData();

            int rssidBm = frame.Parameters[0];
            if (rssidBm > 127)
            {
                rssidBm = -((-rssidBm) & 0xFF);
            }
            rssidBm += 7; //Hardware compensation (?)

            tag.RSSI = rssidBm;
            tag.ProtocolControl = (ushort)(frame.Parameters[1] << 8 | frame.Parameters[2]);

            int epcLength = (frame.Parameters[1] / 8 + 1) * 2;

            var epcBytes = new List<byte>();
            for (int i = 0; i < epcLength - 2; i++)
            {
                epcBytes.Add(frame.Parameters[3 + i]);
            }
            tag.EPC = epcBytes.ToArray();
            tag.CRC = (ushort)(frame.Parameters[epcLength + 1] << 8 | frame.Parameters[epcLength + 2]);
            tag.AntennaNumber = frame.Parameters[3 + epcLength];

            var checkPayload = new List<byte>() { frame.Parameters[1], frame.Parameters[2] };
            checkPayload.AddRange(epcBytes);

            var myCrc = Utils.CRC16.ComputeChecksum(checkPayload.ToArray());

            return myCrc == tag.CRC;
        }

        #endregion
    }

    internal class TagDataRecord
    {
        public SysIotTagData Tag { get; set; }

        public DateTime Touched { get; set; }

        public int Count { get; set; }

        public TagDataRecord(SysIotTagData tag)
        {
            Tag = tag;
        }
    }
}
