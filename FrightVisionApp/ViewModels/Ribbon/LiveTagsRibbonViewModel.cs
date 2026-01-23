using System.Windows.Input;
using FrightVision.App.Commands.Ribbon;
using FrightVision.App.Navigation;


namespace FrightVision.App.ViewModels.Ribbon
{
    internal class LiveTagsRibbonViewModel : ViewModelBase
    {
        #region Members

        private readonly RibbonNavigation _navigation;

        #endregion

        #region Properties

        internal ViewModelBase CurrentViewModel => _navigation.CurrentViewModel;

        #endregion

        #region Commands

        internal ICommand ShowTagsTabCommand { get; }

        internal ICommand ShowReadersTabCommand { get; }

        #endregion

        internal LiveTagsRibbonViewModel()
        {
            _navigation = new RibbonNavigation();
            _navigation.CurrentViewModelChanged += OnCurrentViewModelChanged;

            ShowTagsTabCommand = new NavigateCommand<RibbonTagsPaneViewModel>(_navigation, () => { return new RibbonTagsPaneViewModel(); });
            ShowReadersTabCommand = new NavigateCommand<RibbonReadersPaneViewModel>(_navigation, () => { return new RibbonReadersPaneViewModel(); });
        }

        private void OnCurrentViewModelChanged()
        {
            OnPropertyChanged(nameof(CurrentViewModel));
        }
    }

}