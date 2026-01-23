using CommunityToolkit.Mvvm.Messaging.Messages;
using FrightVision.App.ViewModels.ScenePalette;

namespace FrightVision.App.Messages
{
    internal class SceneShutdownMessage : ValueChangedMessage<SceneItemViewModel>
    {
        internal SceneShutdownMessage(SceneItemViewModel scene) : base(scene) { }
    }
}
