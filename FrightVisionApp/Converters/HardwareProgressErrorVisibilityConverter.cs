using FrightVision.Services;
using System;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using static FrightVision.Services.HardwareService;

namespace FrightVision.App.Converters
{
    public class HardwareProgressErrorVisibilityConverter : IValueConverter
    {
        public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (targetType == value.GetType())
                return value;
            
            var status = (HardwareControlProgress)value;
            object? ret = null;

            if (targetType == typeof(Visibility))
            {
                bool invert = false;

                if (parameter is bool i)
                {
                    invert = i;
                }

                switch (status)
                {
                    case HardwareControlProgress.Errored: 
                        ret = (invert) ? Visibility.Collapsed : Visibility.Visible;
                        break;
                    default:
                        ret = (invert) ? Visibility.Visible : Visibility.Collapsed;
                        break;
                }
            }

            return ret;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
