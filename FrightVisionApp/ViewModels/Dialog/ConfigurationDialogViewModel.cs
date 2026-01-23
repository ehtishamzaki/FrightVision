using CommunityToolkit.Mvvm.Messaging;
using FrightVision.App.Commands;
using FrightVision.App.Messages;
using FrightVision.Data;
using FrightVision.Data.Model;
using FrightVision.Licensing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace FrightVision.App.ViewModels.Dialog
{
    internal class ConfigurationDialogViewModel : PowerUserModalViewModel
    {
        #region Members

        private GlobalConfigurationEntity _originalConfiguration;

        private GlobalConfigurationEntity _updatedConfiguration;

        #endregion

        #region Properties

        
        public string AttractionIdToken
        {
            get { return _updatedConfiguration.AttractionId; }
            set
            {
                _updatedConfiguration.AttractionId = value;
                OnPropertyChanged(nameof(AttractionIdToken));
            }
        }

        public int ClipGroupingBufferTime
        {
            get { return _updatedConfiguration.ClipGroupingBufferTime; }
            set
            {
                _updatedConfiguration.ClipGroupingBufferTime = value;
                OnPropertyChanged(nameof(ClipGroupingBufferTime));
            }
        }

        public bool IsShowEpcToggled
        {
            get { return _updatedConfiguration.ShowEpcInCapureApp; }
            set
            {
                _updatedConfiguration.ShowEpcInCapureApp = value;
                OnPropertyChanged(nameof(IsShowEpcToggled));
            }
        }

        public string LicenseStatus { get; }         

        public bool IsSaveEnabled => _originalConfiguration != _updatedConfiguration;

        #endregion

        public ICommand SaveConfigurationCommand { get; }

        public ICommand CancelCommand { get; }

        public ConfigurationDialogViewModel(GlobalConfigurationEntity config, ILicensingProvider license)
        {
            _originalConfiguration = (GlobalConfigurationEntity)config.Clone();
            _updatedConfiguration = config;

            LicenseStatus = $"Product License ID: {license.DongleIdentifier} - Active Until {license.ExpiryDate:G}";

            SaveConfigurationCommand = new Command(Save);
            CancelCommand = new Command(ReturnToDefault);
        }

        internal void ReturnToDefault()
        {
            if (IsSaveEnabled) 
            {
                _updatedConfiguration = (GlobalConfigurationEntity)_originalConfiguration.Clone();
            }
        }

        internal void Save()
        {
            using (var db = new DatabaseContext())
            {
                db.Update(_updatedConfiguration);
                
                db.SaveChanges();
            }

            if (_updatedConfiguration.ShowEpcInCapureApp != _originalConfiguration.ShowEpcInCapureApp)
            {
                WeakReferenceMessenger.Default.Send(new HideNicknamesChangedMessage(_updatedConfiguration.ShowEpcInCapureApp));
            }

            _originalConfiguration = (GlobalConfigurationEntity)_updatedConfiguration.Clone();

            OnPropertyChanged(nameof(IsSaveEnabled));
        }

        protected override void OnPropertyChanged(string propertyName)
        {
            base.OnPropertyChanged(nameof(IsSaveEnabled));
            base.OnPropertyChanged(propertyName);
        }
    }
}