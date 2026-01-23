using CrypticWizard.RandomWordGenerator;
using FrightVision.Data.Model;
using FrightVision.Devices.RfidReaders;
using FrightVision.Devices.RfidReaders.Dummy;
using FrightVision.Devices.RfidReaders.Face;
using FrightVision.Devices.RfidReaders.SysIOT;
using FrightVision.Models;
using Microsoft.Extensions.Logging;
using System.Net;
using static CrypticWizard.RandomWordGenerator.WordGenerator;

namespace FrightVision.Agents
{
    public class ReaderAgent : AgentBase
    {
        private ShiftEntity _shift;

        private IRfidReader? _reader;

        private IDictionary<string, Tag> _tags = new Dictionary<string, Tag>();

        public ICollection<Tag> LiveTags => _tags.Values;

        public event Action<ICollection<Tag>>? TagsChanged;

        public event Action<IRfidReader.ReaderErrorType, string>? ReaderFaulted;

        private object _lock = new();

        #region Constructor

        public ReaderAgent(ShiftEntity shift, SceneEntity scene, ILogger logger) 
            : base(scene, logger)
        {
            _shift = shift;
            
            try
            {
                IDeviceComms comms;

                //We may need to configure other RFID readers in the future
                switch (_scene.ReaderConfig.ReaderType)
                {
                    case ReaderTypeEnum.SysIOT:
                        {

                            switch (_scene.ReaderConfig.CommsLinkType)
                            {
                                case ReaderConfigurationEntity.LinkType.Ethernet:
                                    {
                                        var ip = IPAddress.Any;
                                        if (!string.IsNullOrWhiteSpace(_scene.ReaderConfig.IpAddress))
                                            ip = IPAddress.Parse(_scene.ReaderConfig.IpAddress);
                                        var port = _scene.ReaderConfig.EthPort;

                                        comms = new SocketDeviceComms(new IPEndPoint(ip, port), _scene.ReaderConfig.DeviceAddress);

                                        break;
                                    }
                                case ReaderConfigurationEntity.LinkType.Unknown:
                                case ReaderConfigurationEntity.LinkType.Serial:
                                default:
                                    throw new NotImplementedException($"RFID Sensor comms type '{_scene.ReaderConfig.CommsLinkType}' not implemented");
                            }
                            _reader = new SR_RU120G09A(comms);

                            break;
                        }
                    case ReaderTypeEnum.Dummy:
                        {
                            _reader = new DummyReaderDevice();
                            break;
                        }
                    case ReaderTypeEnum.Unknown:
                        break;
                    case ReaderTypeEnum.FaceApp:
                        {

                            switch (_scene.ReaderConfig.CommsLinkType)
                            {
                                case ReaderConfigurationEntity.LinkType.Ethernet:
                                    {
                                        var ip = IPAddress.Any;
                                        if (!string.IsNullOrWhiteSpace(_scene.ReaderConfig.IpAddress))
                                            ip = IPAddress.Parse(_scene.ReaderConfig.IpAddress);
                                        var port = _scene.ReaderConfig.EthPort;

                                        comms = new FaceAppComms(new IPEndPoint(ip, port));
                                        break;
                                    }
                                case ReaderConfigurationEntity.LinkType.Unknown:
                                case ReaderConfigurationEntity.LinkType.Serial:
                                default:
                                    throw new NotImplementedException($"face detection app type '{_scene.ReaderConfig.CommsLinkType}' not implemented");
                            }
                            _reader = new FaceAppReader(comms, logger, _scene.CameraConfig.IpAddress);

                            break;
                        }
                    case ReaderTypeEnum.Silion:
                    default:
                        throw new NotImplementedException($"RFID Sensor type '{_scene.ReaderConfig.ReaderType}' not implemented");
                }

                LogInfo($"Configured RFID Sensor '{_scene.ReaderConfig.ReaderType}', address: {_scene.ReaderConfig.IpAddress}:{_scene.ReaderConfig.EthPort}");
                LogPrefix += $"[{_scene.ReaderConfig.ReaderType}] [{_scene.ReaderConfig.IpAddress}] ";
            }
            catch (Exception ex)
            {
                LogError($"Couldn't create RFID Sensor: {ex.Message}");

                Status = DeviceStatus.Error;
                
                return;
            }

            if (_reader is null)
            {
                return;
            }

            _reader.TagDetected += OnTagDetected;
            _reader.TagUpdated += OnTagUpdated;
            _reader.TagUndetected += OnTagUndetected;

            _reader.ReaderFault += (errorType, msg) => LogWarning($"'{errorType}' fault encountered: {msg}");
            _reader.ReaderFault += OnReaderFaultedFilter;
        }

        #endregion

        private void OnReaderFaultedFilter(IRfidReader.ReaderErrorType fault, string msg)
        {
            //Filter out faults when there is no useful way to handle it
            switch (fault)
            {
                case IRfidReader.ReaderErrorType.OpenConnectionError:
                case IRfidReader.ReaderErrorType.CloseConnectionError:
                case IRfidReader.ReaderErrorType.Fatal:
                case IRfidReader.ReaderErrorType.Timeout:
                    {
                        Status = DeviceStatus.Error;
                        ReaderFaulted?.Invoke(fault, msg);
                        
                        break;
                    }
                default:
                    break;
            }
        }

        #region Control Methods

        public override async Task InitialiseAsync()
        {
            if (_reader == null)
            {
                LogInfo($"{nameof(InitialiseAsync)} called on uninitialised sensor");

                return;
            }

            var latestParameters = await ExecuteAsync(() =>
            {
                _reader.Initialise();

                if (_reader is FaceAppReader)
                    return _reader.GetParameters();

                _reader.StartListening();
                IReaderParameters ps = _reader.GetParameters();
                _reader.StopListening();

                return ps;
            });

            try
            {
                if (latestParameters == null ||
                    latestParameters is DummyReaderParameters)
                    return;

                using (var db = new Data.DatabaseContext())
                {
                    db.Attach(_scene.ReaderConfig);
                    latestParameters.UpdateReaderEntity(_scene.ReaderConfig);
                    db.SaveChanges();
                }

                Status = DeviceStatus.Standby;
            }
            catch
            {
                Status = DeviceStatus.Error;

                throw;
            }
        }

        public override async Task StartAsync()
        {
            if (_reader == null)
            {
                LogInfo($"{nameof(StartAsync)} called on uninitialised sensor");

                return;
            }

            await ExecuteAsync(() =>
            {
                _reader.StartListening();

                if (_reader is SR_RU120G09A sysiot)
                    sysiot.StartRead();
            });

            Status = DeviceStatus.Connected;
        }

        public override async Task StopAsync()
        {
            if (_reader == null)
            {
                LogInfo($"{nameof(StopAsync)} called on uninitialised sensor");
                Status = DeviceStatus.Disconnected;
                return;
            }

            await ExecuteAsync(() =>
            {
                if (_reader is SR_RU120G09A sysiot)
                    sysiot.StopRead();

                _reader.StopListening();
            });

            _tags.Clear();
            TagsChanged?.Invoke(_tags.Values);

            Status = DeviceStatus.Disconnected;
        }

        public async Task PowerCycleAsync()
        {
            if (_reader == null)
            {
                LogInfo($"{nameof(PowerCycleAsync)} called on uninitialised sensor");

                return;
            }

            await ExecuteAsync(_reader.PowerCycle);
        }

        public async Task SetParametersAsync()
        {
            if (_reader == null)
            {
                LogInfo($"{nameof(SetParametersAsync)} called on uninitialised sensor");

                return;
            }

            await ExecuteAsync(() =>
            {
                IReaderParameters parameters = _reader switch
                {
                    SR_RU120G09A        => new SysIotReaderParameters(_scene.ReaderConfig),
                    DummyReaderDevice   => new DummyReaderParameters(),
                    FaceAppReader       => new DummyReaderParameters(),
                    _                   => throw new NotImplementedException($"{nameof(SetParametersAsync)} not implemented for sensor {_reader.GetType().Name}"),
                };

                _reader.StartListening();
                _reader.SetParameters(parameters);
                _reader.StopListening();
            });
        }

        #endregion

        #region Inventory Methods

        private void OnTagDetected(TagData td)
        {
            try
            {

                lock (_lock)
                {

                    if (Status != DeviceStatus.Connected)
                        //filter out any late-comers
                        return;

                    var tag = td.GetTag();

                    if (!_tags.ContainsKey(tag.EPC))
                    {
                        using (var db = new Data.DatabaseContext())
                        {
                            var fetched = db.Tags
                                .FirstOrDefault(t => t.EPC == tag.EPC);

                            if (fetched == default)
                            {
                                tag.Label = GenerateRandomLabel();

                                db.Tags.Add(tag);
                                db.SaveChanges();
                            }
                            else
                            {
                                tag.Label = fetched.Label;
                                tag.Id = fetched.Id;
                            }

                            var ev = new Data.Model.EventEntity()
                            {
                                TagId = tag.Id,
                                SceneId = _scene.Id,
                                ShiftId = _shift.Id,
                                TimeStamp = DateTime.Now,
                                Type = Data.Model.EventEntity.EventType.Detected
                            };

                            db.Events.Add(ev);
                            db.SaveChanges();
                        }

                        _tags.Add(tag.EPC, tag);

                        TagsChanged?.Invoke(_tags.Values);
                    }
                    else
                    {
                        LogWarning($"Double-detected tag with EPC '{tag.EPC}'");
                    }

                }
            }
            catch (Exception ex)
            {
                LogError($"OnTagDetected: {ex.Message}\n{ex}");
            }
        }

        private void OnTagUpdated(TagData td)
        {
            try
            {

                lock (_lock)
                {
                    // filter out any late-comers
                    if (Status != DeviceStatus.Connected)
                        return;

                    var epc = td.GetTag().EPC;

                    if (_tags.ContainsKey(epc) == false)
                    {
                        LogWarning($"Updated a tag not currently detected, EPC '{epc}'");
                        return;
                    }

                    var tag = _tags[epc];

                    td.UpdateModel(ref tag);

                    TagsChanged?.Invoke(_tags.Values);
                }
                
            }
            catch (Exception ex)
            {
                LogError($"OnTagUpdated: {ex.Message}\n{ex}");
            }
        }

        private void OnTagUndetected(TagData td)
        {
            try
            {
                lock (_lock)
                {
                    var tag = td.GetTag();

                    if (_tags.Remove(tag.EPC) == false)
                    {
                        LogWarning($"Double-UNdetected tag with EPC '{tag.EPC}'");
                    }
                    else
                    {
                        TagsChanged?.Invoke(_tags.Values);
                    }

                    using (var db = new Data.DatabaseContext())
                    {
                        var t = db.Tags.First(t => t.EPC == tag.EPC);

                        var ev = new Data.Model.EventEntity()
                        {
                            Tag = t,
                            SceneId = _scene.Id,
                            ShiftId = _shift.Id,
                            TimeStamp = DateTime.Now,
                            Type = Data.Model.EventEntity.EventType.Undetected
                        };

                        db.Events?.Add(ev);

                        db.SaveChanges();
                    }
                }
            }
            catch (Exception ex)
            {
                LogError($"OnTagUndetected: {ex.Message}\n{ex}");
            }
        }

        private string GenerateRandomLabel()
        {
            List<PartOfSpeech> pattern = new()
            {
                PartOfSpeech.adj,
                PartOfSpeech.adj,
                PartOfSpeech.noun
            };

            return new WordGenerator().GetPatterns(pattern, ' ', 1).First();
        }

        #endregion
    }
}
