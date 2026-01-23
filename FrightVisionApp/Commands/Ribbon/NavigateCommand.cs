using FrightVision.App.Navigation;
using FrightVision.App.ViewModels;
using System;

namespace FrightVision.App.Commands.Ribbon
{
    internal class NavigateCommand<TViewModel> : CommandBase where TViewModel : ViewModelBase
    {
        private readonly RibbonNavigation _navigationStore;

        private readonly Func<TViewModel> _createViewModel;

        internal NavigateCommand(RibbonNavigation navigation, Func<TViewModel> createViewModel)
        {
            _navigationStore = navigation;
            _createViewModel = createViewModel;
        }

        public override void Execute(object? parameter)
        {
            _navigationStore.CurrentViewModel = _createViewModel();
        }
    }
}
