using CommunityToolkit.Mvvm.Messaging.Messages;

namespace FrightVision.App.Messages
{
    public class HideNicknamesChangedMessage : ValueChangedMessage<bool>
    {
        public HideNicknamesChangedMessage(bool hideNicknames) : base(hideNicknames) { }
    }
}
