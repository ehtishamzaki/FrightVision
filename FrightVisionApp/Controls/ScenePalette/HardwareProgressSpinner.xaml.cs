using FrightVision.Services;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace FrightVision.App.Controls.ScenePalette
{
    /// <summary>
    /// Interaction logic for HardwareProgressSpinner.xaml
    /// </summary>
    public partial class HardwareProgressSpinner : UserControl
    {
        public static readonly DependencyProperty HardwareControlProgressProperty = 
            DependencyProperty.Register(
                nameof(HardwareControlProgress), 
                typeof(HardwareService.HardwareControlProgress), 
                typeof(HardwareProgressSpinner));

        public HardwareService.HardwareControlProgress HardwareControlProgress
        {
            get { return (HardwareService.HardwareControlProgress)GetValue(HardwareControlProgressProperty); }
            set { SetValue(HardwareControlProgressProperty, value); }
        }

        public static readonly DependencyProperty ErrorMessageProperty =
            DependencyProperty.Register(
                nameof(ErrorMessage),
                typeof(string),
                typeof(HardwareProgressSpinner));

        public string ErrorMessage
        {
            get { return (string)GetValue(ErrorMessageProperty); }
            set { SetValue(ErrorMessageProperty, value); }
        }

        public HardwareProgressSpinner()
        {
            InitializeComponent();
        }
    }
}
