using System;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Forms.Integration;

namespace FrightVision.App.Converters
{
    public class WinFormsHostMap : DependencyObject
    {
        public static readonly DependencyProperty ChildProperty
            = DependencyProperty.Register("Child", typeof(Control), typeof(WinFormsHostMap), new PropertyMetadata(propertyChanged));

        public static Control GetChild(WindowsFormsHost o)
        {
            return (Control)o.GetValue(ChildProperty);
        }

        public static void SetChild(WindowsFormsHost o, Control value)
        {
            throw new NotImplementedException();
        }

        static void propertyChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            var t = (sender as WindowsFormsHost).Child as System.Windows.Forms.PictureBox;

            if (t != null)
            {
                t.Text = Convert.ToString(e.NewValue);
            }
        }
    }
}
