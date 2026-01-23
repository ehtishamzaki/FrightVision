using CommunityToolkit.Mvvm.Messaging;
using FrightVision.App.Messages;
using FrightVision.Services;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace FrightVision.App.ViewModels.ScenePalette
{
    internal class SceneItemTagsViewModel : ViewModelBase
    {
        private ObservableCollection<TagItemViewModel> _tags = new ObservableCollection<TagItemViewModel>();

        private bool _hideNicknames;

        public ObservableCollection<TagItemViewModel> Tags
        {
            get { return _tags; }
            set
            {
                _tags = value;
                OnPropertyChanged(nameof(Tags));
            }
        }

        internal SceneItemTagsViewModel(HardwareService hardware, bool hideNicknames)
        {
            _hideNicknames = hideNicknames;

            WeakReferenceMessenger.Default.Register<HideNicknamesChangedMessage>(this, OnHideNicknamesControlMessage);

            hardware.Reader.TagsChanged += (tags) =>
            {
                Tags = new ObservableCollection<TagItemViewModel>(tags.Select(t => new TagItemViewModel(t, _hideNicknames)));
            };
        }

        private void OnHideNicknamesControlMessage(object recipient, HideNicknamesChangedMessage message)
        {
            _hideNicknames = message.Value;
        }
    }
}
