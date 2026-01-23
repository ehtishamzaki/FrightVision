using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FrightVision.App.Messages;
using FrightVision.App.Navigation;
using FrightVision.Data;
using FrightVision.Data.Model;
using FrightVision.Models;
using FrightVision.Services;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace FrightVision.App.ViewModels.ScenePalette
{
    internal class SceneItemViewModel : PowerUserModalViewModel
    {
        #region Members

        SceneEntity _scene;

        HardwareService _hardware;

        SceneItemNavigation _navigation;

        bool _hideNicknames;

        readonly AppSettings _settings = new();

        #endregion

        #region Display Properties

        private DeviceStatus _readerStatus = DeviceStatus.Unknown;

        public DeviceStatus ReaderStatus
        {
            get { return _readerStatus; }
            private set
            {
                _readerStatus = value;
                OnPropertyChanged(nameof(ReaderStatus));
            }
        }

        private DeviceStatus _cameraStatus = DeviceStatus.Unknown;

        public DeviceStatus CameraStatus
        {
            get { return _cameraStatus; }
            private set
            {
                _cameraStatus = value;
                OnPropertyChanged(nameof(CameraStatus));
            }
        }

        private DeviceStatus _recordingStatus = DeviceStatus.Unknown;

        public DeviceStatus RecordingStatus
        {
            get { return _recordingStatus; }
            private set
            {
                _recordingStatus = value;
                OnPropertyChanged(nameof(RecordingStatus));
            }
        }

        public string SceneLabel
        {
            get { return string.IsNullOrWhiteSpace(_scene.Description) ? "\t" : _scene.Description; }
            set
            {
                //Editable Label should interact directly with the DB
                _scene.Description = value;

                using (var db = new DatabaseContext())
                {
                    db.Attach(_scene);
                    db.Update(_scene);
                    db.SaveChanges();
                }

                OnPropertyChanged(nameof(SceneLabel));
            }
        }

        private IntPtr _vpHandle = IntPtr.Zero;

        public string ViewportHandle
        {
            get { return _vpHandle.ToString(); }
            set
            {
                if (IntPtr.TryParse(value, out _vpHandle))
                {
                    OnPropertyChanged(nameof(ViewportHandle));

                    _hardware.Camera.Viewport = _vpHandle;
                }
            }
        }

        private HardwareService.HardwareControlProgress _controlStatus;

        public HardwareService.HardwareControlProgress HardwareControlProgress
        {
            get { return _controlStatus; }
            set 
            { 
                _controlStatus = value;
                OnPropertyChanged(nameof(HardwareControlProgress));
                OnPropertyChanged(nameof(IsProgressSpinnerHidden));
                OnPropertyChanged(nameof(ErrorMessage));
            }
        }

        public string ErrorMessage => HardwareControlProgress == HardwareService.HardwareControlProgress.Errored ? _hardware.ErrorMessage : string.Empty;

        #endregion

        #region Navigation Properties

        public ViewModelBase CurrentPane => _navigation.CurrentPane;

        public bool IsShowingConfig => _navigation.CurrentPane is SceneItemConfigViewModel;

        public bool IsShowingTags => _navigation.CurrentPane is SceneItemTagsViewModel;

        public bool IsProgressSpinnerHidden => HardwareControlProgress == HardwareService.HardwareControlProgress.None ||
                                              HardwareControlProgress == HardwareService.HardwareControlProgress.Completed;
                                              

        private bool _isConfigChanged;

        public bool IsConfigurationChanged
        {
            get { return _isConfigChanged; }
            set
            { 
                _isConfigChanged = value;
                OnPropertyChanged(nameof(IsConfigurationChanged));
            }
        }

        private bool _restartRequired;

        public bool RestartRequired
        {
            get { return _restartRequired; }
            set
            {
                _restartRequired = value;
                OnPropertyChanged(nameof(RestartRequired));
            }
        }

        public bool IsShutdown => _hardware.IsShutdown;

        #endregion

        #region Commands

        public ICommand ShowConfigurationCommand { get; }

        public ICommand CloseConfigurationCommand { get; }

        public ICommand ApplyConfigurationCommand { get; }

        public ICommand ToggleScenePowerCommand { get; }

        #endregion

        #region Constructor

        public SceneItemViewModel(HardwareService hardwareService, bool isActivated, bool hideNicknames) : base(isActivated)
        {
            _hardware = hardwareService;
            _scene = _hardware.Scene;
            _hideNicknames = hideNicknames;

            _navigation = new SceneItemNavigation(new SceneItemTagsViewModel(hardwareService, _hideNicknames));
            _navigation.CurrentPaneChanged += OnPaneChanged;
            _navigation.ConfigurationChanged += OnConfigurationChanged;

            BindHardwareStatus();

            _hardware.HardwareControlProgressChanged += (progress) => { HardwareControlProgress = progress; };

            //Bind buttons
            ApplyConfigurationCommand = new RelayCommand(OnApplyConfiguration);
            ToggleScenePowerCommand = new RelayCommand(_hardware.PowerToggle);
            
            ShowConfigurationCommand = new RelayCommand(() =>
            {
                _navigation.CurrentPane = new SceneItemConfigViewModel(_scene);
            });

            CloseConfigurationCommand = new RelayCommand(() =>
            {
                if (_navigation.CurrentPane is SceneItemConfigViewModel config)
                {
                    config.ReturnToDefault();
                }

                _navigation.CurrentPane = new SceneItemTagsViewModel(_hardware, _hideNicknames);
            });

            WeakReferenceMessenger.Default.Register<ApplicationControlMessage>(this, OnApplicationControlMessage);
            WeakReferenceMessenger.Default.Register<HideNicknamesChangedMessage>(this, OnHideNicknamesControlMessage);
        }

        private void UpdateReaderStatus(DeviceStatus status) { ReaderStatus = status; }
        private void UpdateRecordingStatus(DeviceStatus status) { RecordingStatus = status; }
        private void UpdateCameraStatus(DeviceStatus status)
        {
            CameraStatus = status;
            if (status == DeviceStatus.Disconnected)
            {
                _hardware.Camera.Viewport = _vpHandle;
                OnPropertyChanged(nameof(ViewportHandle));
            }
        }

        private void BindHardwareStatus()
        {
            CameraStatus = _hardware.Camera.Status;
            ReaderStatus = _hardware.Reader.Status;
            RecordingStatus = _hardware.Recorder.Status;

            _hardware.Reader.StatusChaged += UpdateReaderStatus;
            _hardware.Recorder.StatusChaged += UpdateRecordingStatus;
            _hardware.Camera.StatusChaged += UpdateCameraStatus;

            if (CurrentPane is SceneItemTagsViewModel tagsVm)
            {
                _hardware.Reader.TagsChanged += (tags) =>
                {
                    tagsVm.Tags = new ObservableCollection<TagItemViewModel>(tags.Select(t => new TagItemViewModel(t, _hideNicknames)));
                };
            }
            
            _hardware.Camera.Viewport = _vpHandle;
        }

        private void UnbindHardwareStatus()
        {
            _hardware.Reader.StatusChaged -= UpdateReaderStatus;
            _hardware.Recorder.StatusChaged -= UpdateRecordingStatus;
            _hardware.Camera.StatusChaged -= UpdateCameraStatus;
        }

        private async void OnApplyConfiguration()
        {
            if (_navigation.CurrentPane is SceneItemConfigViewModel config)
            {
                //Saving config restart refreshes viewmodel 
                bool restart = RestartRequired;

                config.Save();

                _navigation.CurrentPane = new SceneItemTagsViewModel(_hardware, _hideNicknames);

                config.Dispose();

                await _hardware.ExecuteControlMessage(AppSignal.UserShutdown);
                
                //If device connection parameters change, this will create new hardware objects
                //so we will need to rebind the controls to the new objects
                UnbindHardwareStatus();
                
                await _hardware.ApplyConfigurationAsync();

                BindHardwareStatus();

                await _hardware.ResumeHardwareControlAsync(restart);
            }
        }

        private async void OnApplicationControlMessage(object recipient, ApplicationControlMessage message)
        {
            await _hardware.ExecuteControlMessage(message.Value);

            if (message.Value == AppSignal.UserShutdown)
            {
                WeakReferenceMessenger.Default.Send(new SceneShutdownMessage(this));
                return;
            }

            // check if error message and also the application startup
            // configure the scene to reinitialize after 5s
            if (!string.IsNullOrWhiteSpace(_hardware.ErrorMessage) && 
                message.Value == AppSignal.Startup &&
                int.TryParse(_settings.Config["sceneAutoRecoveryIntervalInSeconds"] ?? "5", out int recoveryInterval))
            {
                await Application.Current.Dispatcher.Invoke(async () => 
                {
                    // check if valid interval
                    if (recoveryInterval <= 0)
                        return;
                    // wait 5s
                    await Task.Delay(TimeSpan.FromSeconds(recoveryInterval));
                    // check if scene is stopped
                    if (IsShutdown)
                        return;
                    // send disconnect meessage to all devices
                    await _hardware.ExecuteControlMessage(AppSignal.UnexpectedShutdown);
                    // reinitialize everything again
                    OnApplicationControlMessage(recipient, message);
                }).ConfigureAwait(false);
            }
        }

        private void OnHideNicknamesControlMessage(object recipient, HideNicknamesChangedMessage message)
        {
            _hideNicknames = message.Value;
        }

        #endregion

        private void OnConfigurationChanged((bool configChanged, bool restartRequired) config)
        {
            IsConfigurationChanged = config.configChanged;
            RestartRequired = config.restartRequired;
        }

        private void OnPaneChanged()
        {
            OnPropertyChanged(nameof(CurrentPane));
            OnPropertyChanged(nameof(IsShowingTags));
            OnPropertyChanged(nameof(IsShowingConfig));     
        }
    }
}
