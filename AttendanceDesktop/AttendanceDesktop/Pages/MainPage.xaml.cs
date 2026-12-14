using System;
using System.Windows;
using System.Windows.Controls;

namespace AttendanceDesktop.Pages
{
    public partial class MainPage : Page
    {
        private QrWindow _qrWindow;

        public MainPage()
        {
            InitializeComponent();
        }

        private void CreateQrButton_Click(object sender, RoutedEventArgs e)
        {
            string group = GroupTextBox.Text.Trim();
            string pair = (PairComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "1";

            if (string.IsNullOrEmpty(group))
            {
                MessageBox.Show("Укажите группу.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string token = $"{group}|pair:{pair}|{Guid.NewGuid():N}";

            if (_qrWindow == null || !_qrWindow.IsLoaded)
                _qrWindow = new QrWindow();

            _qrWindow.UpdateQr(token);
            _qrWindow.Show();
            _qrWindow.Activate();
        }

        private void CreateAttendanceTable_Click(object sender, RoutedEventArgs e)
        {

        }
    }
}