using System;
using System.Windows;
using System.Windows.Controls;
using AttendanceDesktop.Context;
using AttendanceDesktop.Models;

namespace AttendanceDesktop.Pages
{
    public partial class MainPage : Page
    {
        private QrWindow _qrWindow;

        private readonly ApiContext _api = new ApiContext();
        public MainPage()
        {
            InitializeComponent();
        }

        private async void CreateQrButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string group = GroupTextBox.Text.Trim();
                int pair = int.Parse(((ComboBoxItem)PairComboBox.SelectedItem).Content.ToString());

                QrGenerateResponse qr = await _api.GenerateQrAsync(group, pair);

                if (_qrWindow == null || !_qrWindow.IsLoaded)
                    _qrWindow = new QrWindow();

                _qrWindow.UpdateQr(qr.Token);
                _qrWindow.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка связи с сервером: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CreateAttendanceTable_Click(object sender, RoutedEventArgs e)
        {
            string group = GroupTextBox.Text.Trim();
            WeeklyAttendanceWindow window = new WeeklyAttendanceWindow(group);
            window.Show();
        }
    }
}