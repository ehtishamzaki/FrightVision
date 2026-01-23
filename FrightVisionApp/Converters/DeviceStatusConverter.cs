using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using FrightVision.Models;

namespace FrightVision.App.Converters
{
    public class DeviceStatusConverter : IValueConverter
    {
        private static SolidColorBrush DisconnectedColour = Brushes.Gray;

        private static SolidColorBrush StandbyColour = Brushes.Gold;

        private static SolidColorBrush ConnectedColour = Brushes.LimeGreen;

        private static SolidColorBrush ErrorColour = Brushes.Red;

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var status = (DeviceStatus)value;

            switch (status)
            {
                case DeviceStatus.Standby:
                    return StandbyColour;
                case DeviceStatus.Connected:
                    return ConnectedColour;
                case DeviceStatus.Error:
                    return ErrorColour;
                case DeviceStatus.Unknown:
                case DeviceStatus.Disconnected:
                default:
                    return DisconnectedColour;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
