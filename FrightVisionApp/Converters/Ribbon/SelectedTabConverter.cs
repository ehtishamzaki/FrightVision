using System;
using System.Globalization;
using FrightVision.App.ViewModels.Ribbon;
using System.Windows.Data;
using System.Windows.Media;

namespace FrightVision.App.Converters.Ribbon
{
    public class SelectedTabConverter : IValueConverter
    {
        public SolidColorBrush SelectedBrush { get; set; }

        public SolidColorBrush DeselectedBrush { get; set; }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var tabName = (string)parameter;

            return
            tabName == "tags" && value is RibbonTagsPaneViewModel ||
            tabName == "readers" && value is RibbonReadersPaneViewModel
               ? SelectedBrush
               : DeselectedBrush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }

        public SelectedTabConverter()
        {
            SelectedBrush = DeselectedBrush = Brushes.Gray;
        }
    }
}
