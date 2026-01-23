using System;

namespace FrightVision.App.Commands
{
    public class Command : CommandBase
    {
        private Action _action;

        public Command(Action action)
        {
            _action = action;
        }

        public override void Execute(object? parameter)
        {
            _action();
        }
    }
}
