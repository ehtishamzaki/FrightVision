using System;

namespace FrightVision.App.Commands
{
    internal class DialogCommand : CommandBase
    {
        private event Func<bool> DialogAction;

        private readonly Action<object?> _onAccept;

        private readonly Action<object?>? _onCancel;

        public DialogCommand(Func<bool> dialog, Action<object?> onAccept, Action<object?>? onCancel = null)
        {
            DialogAction = dialog;
            _onAccept = onAccept;
            _onCancel = onCancel;
        }

        public override void Execute(object? parameter)
        {
            if (DialogAction())
            {
                _onAccept(parameter);
            }
            else
            {
                _onCancel?.Invoke(parameter);
            }
        }
    }
}
