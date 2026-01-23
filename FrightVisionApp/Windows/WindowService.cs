using CommunityToolkit.Mvvm.Messaging;
using FrightVision.App.Messages;
using FrightVision.App.Controls.ScenePalette;
using FrightVision.Data.Model;
using FrightVision.Models;
using Microsoft.Extensions.Logging;
using FrightVision.Licensing;
using System.Windows;
using FrightVision.App.Keyboard;

namespace FrightVision.App.Windows
{
    /// <summary>
    /// Global control and state for all windows in the application
    /// </summary>
    internal class WindowService
    {
        ScenePaletteWindow _scenePalette;

        KeyboardHook _keyboardHook = new();

        ILogger _logger;

        ILicensingProvider _licensing;

        static internal bool IsPowerUserMode { get; private set; }

        internal WindowService(ShiftEntity shift, GlobalConfigurationEntity configuration, ILogger logger, ILicensingProvider licensing)
        {
            _logger = logger;
            _licensing = licensing;
            _scenePalette = new ScenePaletteWindow()
            {
                Title = $"FrightVision Capture - {shift.Name}",
                DataContext = new ViewModels.ScenePalette.ScenePaletteWindowViewModel(shift, configuration, _logger, _licensing),
            };

            _scenePalette.Loaded += OnScenePaletteLoaded;
            _keyboardHook.KeyCombinationPressed += OnKeyboardCombination;
        }

        internal bool Start()
        {
            Application.Current.MainWindow = _scenePalette;

            return _scenePalette.ShowDialog() ?? false;
        }

        private void OnScenePaletteLoaded(object sender, System.Windows.RoutedEventArgs e)
        {
            _logger.LogInformation("Sending 'StartUp' Application Control Message");

            WeakReferenceMessenger.Default.Send(new ApplicationControlMessage(AppSignal.Startup));
        }

        private void OnKeyboardCombination(object? sender, KeyboardFunction e)
        {
            switch (e)
            {
                case KeyboardFunction.PowerUser:
                    {
                        IsPowerUserMode = !IsPowerUserMode;

                        _logger.LogInformation($"User {(IsPowerUserMode ? "enabled" : "disabled")} PowerUser Mode");

                        WeakReferenceMessenger.Default.Send(new PowerUserModeChangedMessage(IsPowerUserMode));
                        break;
                    }
                default:
                    _logger.LogDebug($"Unhandled key combination received: {e}");
                    break;
            }
        }
    }
}
