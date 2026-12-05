using System.Windows;

namespace YouhouApp
{
    public partial class TextInputDialog : Window
    {
        public TextInputDialog(string title, string prompt, string initialValue)
        {
            InitializeComponent();
            Title = title;
            PromptText.Text = prompt;
            ValueBox.Text = initialValue ?? string.Empty;
            Loaded += (sender, args) =>
            {
                ValueBox.Focus();
                ValueBox.SelectAll();
            };
        }

        public string Value { get; private set; }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            string value = ValueBox.Text.Trim();
            if (value.Length == 0)
            {
                ErrorText.Text = "不能为空";
                return;
            }
            Value = value;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
