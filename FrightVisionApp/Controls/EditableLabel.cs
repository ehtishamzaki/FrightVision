using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FrightVision.App.Controls
{
    public class EditableLabel : Control
    {
        private Label _label;
        private TextBox _textBox;

        static EditableLabel()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(EditableLabel), new FrameworkPropertyMetadata(typeof(EditableLabel)));
        }

        public static readonly DependencyProperty TextProperty =
            DependencyProperty.Register(nameof(Text), typeof(string), typeof(EditableLabel), new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public string Text
        {
            get { return (string)GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            _label = GetTemplateChild("PART_Label") as Label;
            _textBox = GetTemplateChild("PART_TextBox") as TextBox;
            
            //_textBox.Margin = new Thickness(4, 5, 0, 0);

            _textBox.Visibility = Visibility.Collapsed;
            _label.MouseLeftButtonUp += Label_Click;
            _textBox.LostFocus += TextBox_LostFocus;
            _textBox.KeyDown += TextBox_KeyDown;

            UpdateVisualState();
        }

        private void Label_Click(object sender, MouseButtonEventArgs e)
        {
            if (_label != null && _textBox != null)
            {
                _textBox.Text = _label.Content.ToString();
                _label.Visibility = Visibility.Collapsed;
                _textBox.Visibility = Visibility.Visible;
                _textBox.SelectAll();
                System.Windows.Input.Keyboard.Focus(_textBox);
            }
        }

        private void TextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_label != null && _textBox != null)
            {
                _label.Content = string.IsNullOrWhiteSpace(_textBox.Text) ? "\t" : _textBox.Text;
                Text = _textBox.Text;
                _label.Visibility = Visibility.Visible;
                _textBox.Visibility = Visibility.Collapsed;
            }
        }

        private void TextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (_label != null && _textBox != null)
                {
                    _label.Content = _textBox.Text;
                    _label.Visibility = Visibility.Visible;
                    _textBox.Visibility = Visibility.Collapsed;
                }
            }
        }

        private void UpdateVisualState()
        {
            if (Text == null || Text.Length == 0)
            {
                VisualStateManager.GoToState(this, "Empty", true);
            }
            else
            {
                VisualStateManager.GoToState(this, "NotEmpty", true);
            }
        }
    }

}
