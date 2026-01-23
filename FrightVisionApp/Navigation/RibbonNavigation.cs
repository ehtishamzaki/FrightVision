using FrightVision.App.ViewModels;
using FrightVision.App.ViewModels.Ribbon;
using System;

namespace FrightVision.App.Navigation
{
    internal class RibbonNavigation
    {
        private ViewModelBase _currentViewModel;
        internal ViewModelBase CurrentViewModel
        {
            get => _currentViewModel;

            set
            {
                _currentViewModel?.Dispose();
                _currentViewModel = value;
                
                OnCurrentViewModelChanged();
            }
        }

        internal event Action? CurrentViewModelChanged;

        internal RibbonNavigation()
        {
            _currentViewModel = new RibbonTagsPaneViewModel();
        }

        private void OnCurrentViewModelChanged()
        {
            CurrentViewModelChanged?.Invoke();
        }
    }
}
