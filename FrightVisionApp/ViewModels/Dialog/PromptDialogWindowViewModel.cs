using CommunityToolkit.Mvvm.Input;
using System.Windows;

namespace FrightVision.App.ViewModels.Dialog
{
    internal class PromptDialogWindowViewModel : ViewModelBase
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
        /// Set the button text for OK button
        /// Default is 'Yes'
        /// </summary>
        public string OKButtonText { get; set; } = "Yes";

        /// <summary>
        /// Set the button text for OK button
        /// Default is 'No'
        /// </summary>
        public string CancelButtonText { get; set; } = "No";

        #endregion

        #region Commands

        public IRelayCommand<Window> OkayClick_Command { get; }

        public IRelayCommand<Window> CancelClick_Command { get; }

        #endregion 

        public PromptDialogWindowViewModel()
        {
            OkayClick_Command = new RelayCommand<Window>((Window? window) =>
            {

                if (window is null)
                    return;

                window.DialogResult = true;
                window.Close();
            });

            CancelClick_Command = new RelayCommand<Window>((Window? window) =>
            {

                if (window is null)
                {
                    return;
                }

                window.DialogResult = false;
                window.Close();
            });
        }

    }
}
