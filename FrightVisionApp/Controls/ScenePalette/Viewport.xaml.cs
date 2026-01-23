using System.Windows;
using System.Windows.Controls;

namespace FrightVision.App.Controls.ScenePalette
{
    /// <summary>
    /// Interaction logic for Viewport.xaml
    /// </summary>
    public partial class Viewport : UserControl
    {
        public static readonly DependencyProperty MyHandleProperty
                = DependencyProperty.Register("MyHandle", typeof(string), typeof(Viewport), new FrameworkPropertyMetadata(
                "0",
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnPropertyChanged));

        private static void OnPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            //throw new NotImplementedException();
        }

        public string MyHandle
        {
            get { return (string)GetValue(MyHandleProperty); }
            set { SetValue(MyHandleProperty, value); } 
        }

        public Viewport()
        {
            InitializeComponent();
        }

        private void viewportHost_Loaded(object sender, RoutedEventArgs e)
        {
            MyHandle = viewport.Handle.ToString();
        }
    }
}
