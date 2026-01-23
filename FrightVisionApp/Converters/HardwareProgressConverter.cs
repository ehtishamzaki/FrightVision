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
    public class HardwareProgressConverter : IValueConverter
    {
        public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (targetType == value.GetType())
                return value;
            
            var status = (HardwareControlProgress)value;
            object? ret = null;

            if (targetType == typeof(Visibility))
            {
                switch (status)
                {
                    case HardwareControlProgress.Completed:
                    case HardwareControlProgress.None:
                        ret = Visibility.Hidden;
                        break;
                    default:
                        ret = Visibility.Visible;
                        break;
                }
            }
            else if (targetType == typeof(bool))
            {
                //Enable target control when not 'In Progress'

                return status == HardwareControlProgress.None ||
                       status == HardwareControlProgress.Completed ||
                       status == HardwareControlProgress.Errored;
            }
            else if (targetType == typeof(object) && parameter is ResourceDictionary Resources)
            {
                switch (status)
                {    
                    case HardwareControlProgress.Stopping:
                        ret = Resources["statusStopping"] as string;
                        break;
                    case HardwareControlProgress.Initialising:
                        ret = Resources["statusInitialising"] as string;
                        break;
                    case HardwareControlProgress.RestartingReader:
                        ret = Resources["statusRestartingReader"] as string;
                        break;
                    case HardwareControlProgress.Starting:
                        ret = Resources["statusStarting"] as string;
                        break;
                    case HardwareControlProgress.Errored:
                        ret = Resources["statusError"] as string;
                        break;
                    case HardwareControlProgress.Completed:
                    case HardwareControlProgress.None:
                    default:
                        ret = Resources["statusNone"] as string;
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
