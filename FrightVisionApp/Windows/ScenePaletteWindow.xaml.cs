using System.Windows;

namespace FrightVision.App.Controls.ScenePalette
{
    /// <summary>
    /// Interaction logic for ScenePaletteWindow.xaml
    /// </summary>
    public partial class ScenePaletteWindow : Window
    {
        public ScenePaletteWindow()
        {
            InitializeComponent();
        }

        private void Minimise_AppWindow(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }
    }
}
