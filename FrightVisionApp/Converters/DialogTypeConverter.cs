using FrightVision.App.Windows;
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace FrightVision.App.Converters
{
    internal class DialogTypeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // check if dialog value type
            if (value is DialogType dialogType && parameter is ResourceDictionary Resources)
            {
                return Resources[dialogType.ToString()];
            }
                
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
