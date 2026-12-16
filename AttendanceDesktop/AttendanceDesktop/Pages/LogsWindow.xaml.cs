using System.Windows;
using AttendanceDesktop.Context;

namespace AttendanceDesktop.Pages
{
    public partial class LogsWindow : Window
    {
        public LogsWindow()
        {
            InitializeComponent();
            LogsGrid.ItemsSource = ActionLogger.Entries;
        }

        private void ClearLogsButton_Click(object sender, RoutedEventArgs e)
        {
            ActionLogger.Clear();
            ActionLogger.Add("Система", "Журнал очищен пользователем");
        }
    }
}