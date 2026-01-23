using CommunityToolkit.Mvvm.Messaging.Messages;

namespace FrightVision.App.Messages
{
    public class PowerUserModeChangedMessage : ValueChangedMessage<bool>
    {
        public PowerUserModeChangedMessage(bool value) : base(value) { }
    }
}
