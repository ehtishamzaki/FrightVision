using CommunityToolkit.Mvvm.Messaging.Messages;

namespace FrightVision.App.Messages
{
    public class ApplicationControlMessage : ValueChangedMessage<Models.AppSignal>
    {
        public ApplicationControlMessage(Models.AppSignal controlValue) : base(controlValue) { }
    }
}
