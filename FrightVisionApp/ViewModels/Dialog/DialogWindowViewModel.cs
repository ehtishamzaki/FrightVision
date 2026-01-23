using CommunityToolkit.Mvvm.Input;
using FrightVision.App.Windows;
using System.Windows;

namespace FrightVision.App.ViewModels.Dialog
{
    internal class DialogWindowViewModel : ViewModelBase
    {

        #region Properties

        /// <summary>
        /// This will be the Title of the dialog window
        /// Default is 'Fright Vision'
        /// </summary>
        public string Title { get; set; } = "Fright Vision";

        /// <summary>
        /// Set the message you want to display in the dialog
        /// </summary>
        public string? Message { get; set; }

        /// <summary>
        /// Set the dialog message type
        /// </summary>
        public DialogType MessageType { get; set; }

        /// <summary>
        /// Set the button text for OK button
        /// Default is 'Okay'
        /// </summary>
        public string OKButtonText { get; set; } = "Okay";

        #endregion

        #region Commands

        public IRelayCommand<Window> OkayClick_Command { get; }

        #endregion 

        public DialogWindowViewModel()
        {
            OkayClick_Command = new RelayCommand<Window>((Window? window) =>
            {
                if (window is null)
                    return;

                window.DialogResult = true;
                window.Close();
            });
        }
    }
}
