using System.ComponentModel;

namespace FrightVision.App.ViewModels
{
    internal abstract class ViewModelBase : INotifyPropertyChanged
    {
        public bool IsDemoMode { get; }

        public event PropertyChangedEventHandler? PropertyChanged;

        public ViewModelBase(bool isActivated = true)
        {
            IsDemoMode = !isActivated;
        }

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        internal virtual void Dispose() { }
    }
}
