using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;

namespace FrightVision.App.Keyboard
{
    internal static class KeyCombinationMap
    {
        private static Dictionary<(ModifierKeys modifiers, Key key), KeyboardFunction> _map = new()
        { 
            { (ModifierKeys.Control | ModifierKeys.Shift, Key.P), KeyboardFunction.PowerUser },
        };
        
        internal static KeyboardFunction GetCombination(ModifierKeys modifiers, Key key)
        {
            if (_map.TryGetValue((modifiers, key), out KeyboardFunction keyboardCombination))
            {
                return keyboardCombination;
            }
            else
            {
                return KeyboardFunction.Unknown;
            }
        }

        internal static void UpdateCombinations(ICollection<(ModifierKeys mods, Key key, KeyboardFunction combo)> combinations)
        {
            //todo: test on duplicate keys
            _map = combinations.ToDictionary(x => (x.mods, x.key), y => y.combo);
        }
    }
}
