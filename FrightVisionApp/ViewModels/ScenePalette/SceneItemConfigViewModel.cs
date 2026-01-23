using CommunityToolkit.Mvvm.Messaging;
using FrightVision.App.Messages;
using FrightVision.Data;
using FrightVision.Data.Model;
using System;

namespace FrightVision.App.ViewModels.ScenePalette
{
    internal class SceneItemConfigViewModel : PowerUserModalViewModel
    {
        private SceneEntity _scene;

        private ReaderConfigurationEntity _originalReaderConfig;

        private CameraConfigurationEntity _originalCameraConfig;

        private (int leadIn, int leadOut) _originalSceneConfig;

        #region Reader Properties

        public ReaderTypeEnum ReaderType
        {
            get { return _scene.ReaderConfig.ReaderType; }
            set
            {
                _scene.ReaderConfig.ReaderType = value;
                OnPropertyChanged(nameof(ReaderType));
                OnPropertyChanged(nameof(IsFaceAppReader));
            }
        }

        public string ReaderIp
        {
            get { return _scene.ReaderConfig.IpAddress; }
            set
            {
                _scene.ReaderConfig.IpAddress = value;

                OnPropertyChanged(nameof(ReaderIp));
            }
        }

        public string ReaderPort
        {
            get { return _scene.ReaderConfig.EthPort.ToString(); }
            set
            {
                if (int.TryParse(value, out int port))
                {
                    _scene.ReaderConfig.EthPort = port;

                    OnPropertyChanged(nameof(ReaderPort));
                }
            }
        }

        public string ReaderDeviceAddress
        {
            get { return _scene.ReaderConfig.DeviceAddress.ToString(); }
            set
            {
                if (byte.TryParse(value, out byte port))
                {
                    _scene.ReaderConfig.DeviceAddress = port;

                    OnPropertyChanged(nameof(ReaderDeviceAddress));
                }
            }
        }

        public bool BeepOnDetection
        {
            get { return _scene.ReaderConfig.BeepEnabled; }
            set
            {
                _scene.ReaderConfig.BeepEnabled = value;

                OnPropertyChanged(nameof(BeepOnDetection));
            }
        }

        public int AntennaPower
        {
            get { return _scene.ReaderConfig.AntennaPower; }
            set
            {
                _scene.ReaderConfig.AntennaPower = value;

                OnPropertyChanged(nameof(AntennaPower));
            }
        }

        public int InventoryAlgorithm
        {
            get { return _scene.ReaderConfig.InventoryAlgorithm; }
            set
            {
                _scene.ReaderConfig.InventoryAlgorithm = value;

                OnPropertyChanged(nameof(InventoryAlgorithm));
            }
        }

        public int QValue
        {
            get { return _scene.ReaderConfig.QValue; }
            set
            {
                _scene.ReaderConfig.QValue = value;

                OnPropertyChanged(nameof(QValue));
            }
        }

        public bool IsFaceAppReader
        {
            get
            {
                return ReaderType == ReaderTypeEnum.FaceApp;
            }
        }

        #endregion

        #region Camera Properties

        public IpCameraType CameraType
        {
            get { return _scene.CameraConfig.CameraType; }
            set
            {
                _scene.CameraConfig.CameraType = value;

                OnPropertyChanged(nameof(CameraType));
            }
        }

        public string CameraIp
        {
            get { return _scene.CameraConfig.IpAddress; }
            set
            {
                _scene.CameraConfig.IpAddress = value;

                OnPropertyChanged(nameof(CameraIp));
            }
        }

        public string CameraPreviewPort
        {
            get { return _scene.CameraConfig.MonitoringPort.ToString(); }
            set
            {
                if (ushort.TryParse(value, out ushort port))
                {
                    _scene.CameraConfig.MonitoringPort = port;

                    OnPropertyChanged(nameof(CameraPreviewPort));
                }
            }
        }

        public string CameraRtspPort
        {
            get { return _scene.CameraConfig.RstpPort.ToString(); }
            set
            {
                if (ushort.TryParse(value, out ushort port))
                {
                    _scene.CameraConfig.RstpPort = port;

                    OnPropertyChanged(nameof(CameraRtspPort));
                }
            }
        }

        public int CameraChannel
        {
            get { return _scene.CameraConfig.Channel; }
            set
            {
                _scene.CameraConfig.Channel = value;
                OnPropertyChanged(nameof(CameraChannel));
            }
        }

        public string CameraUsername
        {
            get { return _scene.CameraConfig.Username; }
            set
            {
                _scene.CameraConfig.Username = value;

                OnPropertyChanged(nameof(CameraUsername));
            }
        }

        public string CameraPassword
        {
            get { return _scene.CameraConfig.Password; }
            set
            {
                _scene.CameraConfig.Password = value;

                OnPropertyChanged(nameof(CameraPassword));
            }
        }

        #endregion

        #region Recording Properties

        public int LeadIn
        {
            get { return _scene.LeadIn; }
            set
            {
                _scene.LeadIn = value;

                OnPropertyChanged(nameof(LeadIn));
            }
        }

        public int LeadOut
        {
            get { return _scene.LeadOut; }
            set
            {
                _scene.LeadOut = value;

                OnPropertyChanged(nameof(LeadOut));
            }
        }

        #endregion

        #region Other Properties

        public bool IsConfigurationChanged => _originalReaderConfig != _scene.ReaderConfig ||
                                              _originalCameraConfig != _scene.CameraConfig ||
                                              _originalSceneConfig != (_scene.LeadIn, _scene.LeadOut);

        private bool _isRestartRequired => _originalReaderConfig.BeepEnabled != _scene.ReaderConfig.BeepEnabled ||
                                         _originalReaderConfig.AntennaPower != _scene.ReaderConfig.AntennaPower;

        public event Action<(bool configChange, bool restartRequired)> ConfigurationChanged = delegate { };

        #endregion

        internal SceneItemConfigViewModel(SceneEntity scene)
        {
            _scene = scene;
            _originalSceneConfig = (scene.LeadIn, scene.LeadOut);
            _originalCameraConfig = (CameraConfigurationEntity)scene.CameraConfig.Clone();
            _originalReaderConfig = (ReaderConfigurationEntity)scene.ReaderConfig.Clone();
        }

        internal void ReturnToDefault()
        {
            _scene.ReaderConfig = _originalReaderConfig;
            _scene.CameraConfig = _originalCameraConfig;
            _scene.LeadIn = _originalSceneConfig.leadIn;
            _scene.LeadOut = _originalSceneConfig.leadOut;

            OnPropertyChanged(nameof(ConfigurationChanged));
        }

        internal void Save()
        {
            using (var db = new DatabaseContext())
            {
                db.Update(_scene);
                db.Update(_scene.CameraConfig);
                db.Update(_scene.ReaderConfig);
                db.SaveChanges();
            }

            _originalSceneConfig = (_scene.LeadIn, _scene.LeadOut);
            _originalCameraConfig = (CameraConfigurationEntity)_scene.CameraConfig.Clone();
            _originalReaderConfig = (ReaderConfigurationEntity)_scene.ReaderConfig.Clone();

            OnPropertyChanged(nameof(ConfigurationChanged));
        }

        protected override void OnPropertyChanged(string propertyName)
        {
            base.OnPropertyChanged(nameof(IsConfigurationChanged));
            base.OnPropertyChanged(propertyName);
            
            //Notify parent controls
            ConfigurationChanged((IsConfigurationChanged, _isRestartRequired));
        }
    }
}
