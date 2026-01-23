using FrightVision.App.Controls;
using FrightVision.App.Controls.Dialog;
using FrightVision.App.Controls.ScenePalette;
using FrightVision.App.ViewModels.Dialog;
using FrightVision.Data.Model;
using FrightVision.Licensing;
using System.Windows;

namespace FrightVision.App.Windows
{
    public static class DialogService
    {
        private static Window _main = Application.Current.MainWindow;

        private static (InProgressDialogWindow? dialog, ScenePaletteWindow main) _shutdownWindows;

        public static void ShowDialog(string message, DialogType type = DialogType.Info, string title = "Fright Vision", string okButtonText = "Okay")
        {
            DialogWindow _dialog = new()
            {
                DataContext = new DialogWindowViewModel()
                {
                    Title = title,
                    Message = message,
                    MessageType = type,
                    OKButtonText = okButtonText
                },
                //Owner = _main
            };

            _dialog.ShowDialog();
        }

        public static bool ShowPrompt(string prompt, string title = "Fright Vision", string okButtonText = "Yes", string cancelButtonText = "No")
        {
            PromptDialogWindowViewModel dialogVM = new()
            {
                Title = title,
                Message = prompt,
                OKButtonText = okButtonText,
                CancelButtonText = cancelButtonText
            };

            // create a new dialog window with the view model context
            PromptDialogWindow _dialog = new()
            {
                DataContext = dialogVM,
                Owner = Application.Current.MainWindow
            };
            
            _dialog.ShowDialog();

            return _dialog.DialogResult == true;
        }

        public static void ShowShutdownDialog(ScenePaletteWindow window)
        {
            if (_shutdownWindows.dialog != null)
            {
                _shutdownWindows.dialog.Activate();

                return;
            }

            _shutdownWindows.main = window;
            _shutdownWindows.dialog = new()
            {
                DataContext = new InProgressDialogWindowViewModel(
                    title: "Shutting Down Frightvision",
                    message: "Please wait while the system shuts down..."),
                //todo: No Owner Window, at least until we've figured out how delay closing the Scene Window
                //before this is called
            };

            _shutdownWindows.dialog.ShowDialog();
        }

        public static void CloseShutdownDialog()
        {
            if (_shutdownWindows.dialog == null)
            {
                return;
            }

            _shutdownWindows.dialog.Close();
            _shutdownWindows.dialog = null;

            _shutdownWindows.main.Close();
        }

        public static void ShowConfigurationWindow(ref GlobalConfigurationEntity config, ref ILicensingProvider license)
        {
            ConfigurationDialog configDialog = new()
            {
                DataContext = new ConfigurationDialogViewModel(config, license),
                Owner = _main
            };

            _ = configDialog.ShowDialog();
        }
    }
}
