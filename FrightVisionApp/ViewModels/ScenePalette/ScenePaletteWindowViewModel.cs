using CommunityToolkit.Mvvm.Messaging;
using FrightVision.App.Commands;
using FrightVision.App.Controls.ScenePalette;
using FrightVision.App.Messages;
using FrightVision.App.Windows;
using FrightVision.Data.Model;
using FrightVision.Licensing;
using FrightVision.Models;
using FrightVision.Services;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Windows.Input;

namespace FrightVision.App.ViewModels.ScenePalette
{
    internal class ScenePaletteWindowViewModel : PowerUserModalViewModel
    {
        #region Members

        private ShiftEntity _shift;

        private GlobalConfigurationEntity _globalConfiguration;

        private readonly ILogger _logger;

        #endregion

        #region Properties

        private ObservableCollection<SceneItemViewModel> _scenes = new();
        
        public ObservableCollection<SceneItemViewModel> Scenes
        {
            get { return _scenes; }
            private set
            {
                _scenes = value;
                OnPropertyChanged(nameof(Scenes));
            }
        }

        public string AppVersion { get; } = Assembly.GetExecutingAssembly().GetName().Version!.ToString(3);

        private string _licenceInfo = string.Empty;
        public string LicenceInfo
        {
            get { return _licenceInfo; }
            private set
            {
                _licenceInfo = value;
                OnPropertyChanged(nameof(LicenceInfo));
            }
        }

        private string _appStatus = string.Empty;
        public string AppStatus
        {
            get { return _appStatus; }
            private set
            {
                _appStatus = value;
                OnPropertyChanged(nameof(AppStatus));
            }
        }

        private bool _isPowerNotBusy = true;
        public bool IsPowerNotBusy
        {
            get => _isPowerNotBusy;
            set
            {
                _isPowerNotBusy = value;
                OnPropertyChanged(nameof(IsPowerNotBusy));
            }
        }

        #endregion

        #region Commands

        public ICommand MasterPowerToggleCommand { get; }

        public ICommand ShowGlobalConfigurationCommand { get; }

        #endregion

        internal ScenePaletteWindowViewModel(ShiftEntity shift, GlobalConfigurationEntity config, ILogger logger, ILicensingProvider licensing) : base(licensing.IsActive)
        {
            LicenceInfo = IsDemoMode ? "Demo Mode" : licensing.DongleIdentifier ?? throw new NullReferenceException("Couldn't indentify license dongle");

            _shift = shift;
            _globalConfiguration = config;
            _logger = logger;

            IsPowerNotBusy = false;

            using (var db = new Data.DatabaseContext())
            {
                db.Attach(_shift);
                db.Entry(shift.Outlay).Collection(o => o.Scenes).Load();

                _logger.LogInformation($"Found {_shift.Outlay.Scenes.Count} scenes in outlay '{_shift.Outlay.Name}'");

                foreach (var scene in _shift.Outlay.Scenes)
                {
                    HardwareService hardware = new HardwareService(scene, shift, logger);

                    Scenes.Add(new SceneItemViewModel(hardware, licensing.IsActive, config.ShowEpcInCapureApp));
                }
            }

            IsPowerNotBusy = true;

            MasterPowerToggleCommand = new DialogCommand(
                () => DialogService.ShowPrompt("Are you sure you would like to close FrightVision Capture?"),
                StartShutdown);

            //Handle updating the configuration model within the dialog itself
            ShowGlobalConfigurationCommand = new Command(
                () => DialogService.ShowConfigurationWindow(ref _globalConfiguration, ref licensing)
            );

            WeakReferenceMessenger.Default.Register<SceneShutdownMessage>(this, OnSceneShutdown);
        }

        internal void StartShutdown(object? parameter)
        {
            if (parameter is not ScenePaletteWindow window)
            {
                throw new ArgumentException($"{nameof(MasterPowerToggleCommand)} was invoked with the wrong argument type: " +
                    $"{parameter?.GetType().Name}");
            }

            _logger.LogInformation($"Application shutdown requested from {nameof(ScenePaletteWindow)}");

            //Use messenger as sharing 'shutdown' tasks is difficult across threads
            WeakReferenceMessenger.Default.Send(new ApplicationControlMessage(AppSignal.UserShutdown));

            DialogService.ShowShutdownDialog(window);
        }

        private void OnSceneShutdown(object recipient, SceneShutdownMessage message)
        {
            _logger.LogInformation($"Scene '{message.Value.SceneLabel}' shutdown after user-initiated request");

            // close the dialog if all scenes are shutdowned
            if (Scenes.All(s => s.IsShutdown))
                DialogService.CloseShutdownDialog();
        }
    }
}
