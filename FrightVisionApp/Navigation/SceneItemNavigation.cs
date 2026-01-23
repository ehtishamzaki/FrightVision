using FrightVision.App.ViewModels;
using System;
using FrightVision.App.ViewModels.ScenePalette;

namespace FrightVision.App.Navigation
{
    internal class SceneItemNavigation
    {
        private ViewModelBase _currentPane;

        internal ViewModelBase CurrentPane
        {
            get => _currentPane;

            set
            {
                if (_currentPane is SceneItemConfigViewModel outBoundVm)
                {
                    outBoundVm.ConfigurationChanged -= OnConfigurationChanged;
                }

                if (value is SceneItemConfigViewModel inboundVm)
                {
                    inboundVm.ConfigurationChanged += OnConfigurationChanged;
                }

                _currentPane?.Dispose();
                _currentPane = value;

                CurrentPaneChanged?.Invoke();
            }
        }

        private void OnConfigurationChanged((bool configChange, bool restartRequired) configMsg)
        {
            ConfigurationChanged?.Invoke(configMsg);
        }

        internal event Action? CurrentPaneChanged;

        internal event Action<(bool configChanged, bool restartRequired)>? ConfigurationChanged;

        internal SceneItemNavigation(ViewModelBase initialPane)
        {
            _currentPane = initialPane;
        }
    }
}
