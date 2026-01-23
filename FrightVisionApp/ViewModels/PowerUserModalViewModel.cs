using CommunityToolkit.Mvvm.Messaging;
using FrightVision.App.Messages;
using FrightVision.App.Windows;

namespace FrightVision.App.ViewModels
{    
    internal abstract class PowerUserModalViewModel : ViewModelBase
    {
        protected bool _isPowerUserMode;

        public bool IsPowerUserMode
        {
            get { return _isPowerUserMode; }
            set
            {
                _isPowerUserMode = value;
                OnPropertyChanged(nameof(IsPowerUserMode));
            }
        }

        internal PowerUserModalViewModel(bool isActivated = true) : base(isActivated)
        {
            _isPowerUserMode = WindowService.IsPowerUserMode;

            WeakReferenceMessenger.Default.Register<PowerUserModeChangedMessage>(this, (o, modeChange) => IsPowerUserMode = modeChange.Value);
        }
    }
}
