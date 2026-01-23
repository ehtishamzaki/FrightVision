using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;
using System;

namespace FrightVision.App.Converters
{
    public class InverseBooleanToVisibilityConverter : IValueConverter
    {
        private readonly BooleanToVisibilityConverter _converter = new BooleanToVisibilityConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool boolValue = false;
            if (value is bool)
                boolValue = (bool)value;
            else if (value is bool?)
                boolValue = (bool?)value ?? false;

            return _converter.Convert(!boolValue, targetType, parameter, culture);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}