namespace FrightVision.App.ViewModels.Dialog
{
    internal class InProgressDialogWindowViewModel : ViewModelBase
    {
        #region Properties

        public string Title { get; set; } = "Fright Vision";

        public string? Message { get; set; }

        private string _progressMessage = string.Empty;
        public string ProgressMessage
        {
            get { return _progressMessage; }
            set 
            { 
                _progressMessage = value; 
                OnPropertyChanged(nameof(ProgressMessage));
            }
        }

        #endregion

        public InProgressDialogWindowViewModel(string title, string message)
        {
            Title = title;
            Message = message;
        }
    }
}
